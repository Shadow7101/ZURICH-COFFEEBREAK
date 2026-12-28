using System.Globalization;
using CoffeeBreak.Application.Common;
using CoffeeBreak.Application.Security.Authorization;
using CoffeeBreak.Domain.Interfaces.Repositories.CoffeeBreak;
using CoffeeBreak.Domain.Interfaces.Services.Security;
using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.Entities.CoffeeBreak;
using CoffeeBreak.Domain.Model.More;
using Microsoft.Extensions.Logging;

namespace CoffeeBreak.Application.Orders;

/// <summary>
/// Pedidos não seguem a cadeia de CRUD: cada operação tem a própria regra de autorização. A autorização não é cacheada.
/// </summary>
public class OrderService(
    IOrdersRepository orders, ICoffeeBreakAccess access, Authorizer authorizer, DataCache cache,
    IEmailSender email, CoffeeBreakSettings settings, ILogger<OrderService> logger)
{
    private const string OwnOrder = "Você não pode aprovar ou rejeitar um pedido que criou.";

    // ---------- Consultas ----------

    public async Task<PagedResult<OrderShort>> GetAll(OrderListRequest request, Guid userId, CancellationToken cancellationToken)
    {
        var permission = await Require(userId, SecurityActionIds.List, cancellationToken);
        var query = new ListQuery(request.Page, request.PageSize, request.Search)
        { Sort = request.Sort, Descending = request.Descending, Scope = permission.ToFilter() };
        return await orders.GetAll(query, request, permission.IsAdministrator, cancellationToken);
    }

    public async Task<OrderResponse> Get(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        await EnsureReadable(id, userId, cancellationToken);
        var response = await orders.Get(id, cancellationToken) ?? throw NotFound();
        response.AllowedActions = await AllowedActions((await orders.GetInfo(id, cancellationToken))!, userId, cancellationToken);
        return response;
    }

    public async Task<IReadOnlyList<OrderHistoryItem>> History(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        await EnsureReadable(id, userId, cancellationToken);
        return await orders.History(id, cancellationToken);
    }

    // ---------- Rascunho ----------

    public async Task<Guid> Create(OrderRequest request, Guid userId, CancellationToken cancellationToken)
    {
        var permission = await Require(userId, SecurityActionIds.Create, cancellationToken, ScopeIds.Team);
        await EnsureInternal(userId, cancellationToken);
        await EnsurePlacement(permission, request.UnitId!.Value, request.TeamId, cancellationToken);
        return await cache.Write(() => orders.Create(request, userId, cancellationToken));
    }

    public async Task Update(Guid id, OrderRequest request, Guid userId, CancellationToken cancellationToken)
    {
        var permission = await EnsureEditable(id, userId, cancellationToken);
        var info = await orders.GetInfo(id, cancellationToken) ?? throw NotFound();
        if (info.UnitId != request.UnitId || info.TeamId != request.TeamId)
            // Trocar de unidade descarta a equipe antiga; só a equipe informada da nova precisa estar ao alcance.
            await EnsurePlacement(permission, request.UnitId!.Value,
                info.UnitId != request.UnitId && info.TeamId == request.TeamId ? null : request.TeamId, cancellationToken);
        await cache.Write(() => orders.Update(id, request, userId, cancellationToken));
    }

    public async Task AddItem(Guid id, OrderItemRequest request, Guid userId, CancellationToken cancellationToken)
    {
        await EnsureEditable(id, userId, cancellationToken);
        await cache.Write(() => orders.AddItem(id, request, userId, cancellationToken));
    }

    public async Task ChangeItem(Guid id, Guid itemId, OrderItemChange request, Guid userId, CancellationToken cancellationToken)
    {
        await EnsureEditable(id, userId, cancellationToken);
        await cache.Write(() => orders.ChangeItem(id, itemId, request, userId, cancellationToken));
    }

    public async Task RemoveItem(Guid id, Guid itemId, byte[]? version, Guid userId, CancellationToken cancellationToken)
    {
        await EnsureEditable(id, userId, cancellationToken);
        await cache.Write(() => orders.RemoveItem(id, itemId, version, userId, cancellationToken));
    }

    public async Task<Guid> Clone(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        await EnsureReadable(id, userId, cancellationToken);
        var permission = await Require(userId, SecurityActionIds.Create, cancellationToken, ScopeIds.Team);
        await EnsureInternal(userId, cancellationToken);
        var info = await orders.GetInfo(id, cancellationToken) ?? throw NotFound();
        await EnsurePlacement(permission, info.UnitId, null, cancellationToken);
        return await cache.Write(() => orders.Clone(id, permission.ToFilter(), cancellationToken));
    }

    // ---------- Transições ----------

    public async Task Submit(Guid id, byte[]? version, Guid userId, CancellationToken cancellationToken)
    {
        await EnsureEditable(id, userId, cancellationToken);
        await cache.Write(() => orders.Submit(id, version, userId, cancellationToken));
        await Notify(id, "aguarda sua aprovação",
            () => orders.ApproverEmails(id, OrderStatus.PendingCECOApproval, cancellationToken), null, cancellationToken);
    }

    public async Task Decide(Guid id, bool approve, string? reason, byte[]? version, Guid userId,
        CancellationToken cancellationToken)
    {
        var permission = await Require(userId, SecurityActionIds.Approve, cancellationToken);
        var info = await orders.GetInfo(id, cancellationToken) ?? throw NotFound();
        permission.EnsureReachable(await orders.InScope(permission.ToFilter(), id, cancellationToken));
        if (info.CreatedById == userId)
            throw new ForbiddenException(OwnOrder);
        if (info.Status is OrderStatus.PendingCECOApproval or OrderStatus.PendingSupplierApproval)
            Authorizer.Ensure(await CanDecide(info, userId, permission.IsAdministrator, cancellationToken));

        await cache.Write(() => orders.Decide(id, approve, reason, version, userId, cancellationToken));

        var creator = async () => (IReadOnlyList<string>)[(await orders.GetMail(id, cancellationToken)).CreatorEmail];
        if (!approve)
            await Notify(id, "foi rejeitado", creator, reason, cancellationToken);
        else if (info.Status == OrderStatus.PendingCECOApproval)
            await Notify(id, "aguarda aprovação do fornecedor",
                () => orders.ApproverEmails(id, OrderStatus.PendingSupplierApproval, cancellationToken), null, cancellationToken);
        else
            await Notify(id, "foi aprovado", creator, null, cancellationToken);
    }

    public async Task Cancel(Guid id, string? reason, byte[]? version, Guid userId, CancellationToken cancellationToken)
    {
        var info = await orders.GetInfo(id, cancellationToken);
        Permission permission;
        if (info?.Status == OrderStatus.Approved)
        {
            // Cancelamento administrativo de um pedido aprovado exige o direito de Excluir.
            permission = await Require(userId, SecurityActionIds.Delete, cancellationToken);
            await EnsureInternal(userId, cancellationToken);
            permission.EnsureReachable(await orders.InScope(permission.ToFilter(), id, cancellationToken));
        }
        else if (info?.CreatedById == userId)
            await Require(userId, SecurityActionIds.Read, cancellationToken);
        else
            await EnsureEditable(id, userId, cancellationToken);
        if (info == null)
            throw NotFound();

        await cache.Write(() => orders.Cancel(id, reason, version, userId, cancellationToken));

        // O fornecedor só é avisado se o pedido já tinha chegado a ele.
        if (info.Status is OrderStatus.PendingSupplierApproval or OrderStatus.Approved)
            await Notify(id, "foi cancelado", () => orders.SupplierEmails(id, cancellationToken), reason, cancellationToken);
        if (info.CreatedById != userId)
            await Notify(id, "foi cancelado",
                async () => [(await orders.GetMail(id, cancellationToken)).CreatorEmail], reason, cancellationToken);
    }

    // ---------- Listas de seleção ----------

    public async Task<IReadOnlyList<OrderOption>> UnitOptions(Guid userId, CancellationToken cancellationToken)
        => await orders.UnitOptions(await Placement(userId, cancellationToken), cancellationToken);

    public async Task<IReadOnlyList<OrderOption>> TeamOptions(Guid unitId, Guid userId, CancellationToken cancellationToken)
        => await orders.TeamOptions(await Placement(userId, cancellationToken), unitId, cancellationToken);

    public async Task<IReadOnlyList<LocationOption>> LocationOptions(Guid unitId, Guid userId, CancellationToken cancellationToken)
        => await orders.LocationOptions(await Placement(userId, cancellationToken), unitId, cancellationToken);

    public async Task<IReadOnlyList<OrderOption>> SupplierOptions(Guid unitId, Guid userId, CancellationToken cancellationToken)
        => await orders.SupplierOptions(await Placement(userId, cancellationToken), unitId, cancellationToken);

    public async Task<IReadOnlyList<ProductOption>> ProductOptions(Guid supplierId, string? search, Guid userId,
        CancellationToken cancellationToken)
    {
        await Placement(userId, cancellationToken);
        return await orders.ProductOptions(supplierId, search, cancellationToken);
    }

    // ---------- Autorização ----------

    private Task<Permission> Require(Guid userId, int action, CancellationToken cancellationToken, int minimumScope = ScopeIds.Own)
        => authorizer.Require(userId, ResourceKeys.Orders, action, cancellationToken, minimumScope);

    private async Task<ScopeFilter> Placement(Guid userId, CancellationToken cancellationToken)
    {
        var permission = await Require(userId, SecurityActionIds.Create, cancellationToken, ScopeIds.Team);
        await EnsureInternal(userId, cancellationToken);
        return permission.ToFilter();
    }

    private async Task EnsureInternal(Guid userId, CancellationToken cancellationToken)
        => Authorizer.Ensure(!await access.IsSupplierUser(userId, cancellationToken));

    private async Task EnsureReadable(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var permission = await Require(userId, SecurityActionIds.Read, cancellationToken);
        if (!await orders.InScope(permission.ToFilter(), id, cancellationToken))
            throw NotFound(); // fora do alcance é indistinguível de inexistente
    }

    private async Task<Permission> EnsureEditable(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        var permission = await Require(userId, SecurityActionIds.Update, cancellationToken);
        await EnsureInternal(userId, cancellationToken);
        permission.EnsureReachable(await orders.InScope(permission.ToFilter(), id, cancellationToken));
        return permission;
    }

    /// <summary>A unidade e a equipe do pedido precisam estar ao alcance de quem grava.</summary>
    private async Task EnsurePlacement(Permission permission, Guid unitId, Guid? teamId, CancellationToken cancellationToken)
    {
        if (permission.IsAdministrator)
            return;
        Authorizer.Ensure(await access.UnitAllowed(permission.ToFilter(), unitId, cancellationToken));
        if (teamId is { } team)
            Authorizer.Ensure(await orders.TeamAllowed(permission.ToFilter(), team, cancellationToken));
    }

    /// <summary>CECO: alguém da equipe do pedido (ou o Administrador). Fornecedor: alguém vinculado a ele.</summary>
    private async Task<bool> CanDecide(OrderInfo info, Guid userId, bool isAdministrator, CancellationToken cancellationToken)
    {
        if (info.Status == OrderStatus.PendingCECOApproval)
            return !await access.IsSupplierUser(userId, cancellationToken)
                && (isAdministrator || (info.TeamId is { } teamId && await orders.IsTeamMember(userId, teamId, cancellationToken)));

        return info.SupplierId is { } supplierId && await access.IsLinkedToSupplier(userId, supplierId, cancellationToken);
    }

    private async Task<List<string>> AllowedActions(OrderInfo info, Guid userId, CancellationToken cancellationToken)
    {
        var rights = await authorizer.Repository.GetAccess(userId, cancellationToken);
        var actions = new List<string>();
        if (rights == null)
            return actions;

        async Task<bool> Can(int action, int minimum = ScopeIds.Own)
        {
            var scope = rights.ScopeFor(ResourceKeys.Orders, action);
            return scope >= minimum && await orders.InScope(new ScopeFilter(userId, scope), info.Id, cancellationToken);
        }

        var external = await access.IsSupplierUser(userId, cancellationToken);
        var pending = info.Status is OrderStatus.PendingCECOApproval or OrderStatus.PendingSupplierApproval;
        var update = !external && await Can(SecurityActionIds.Update);

        if (info.Status == OrderStatus.Draft && update)
            actions.AddRange(["edit", "submit"]);
        if (pending && info.CreatedById != userId && await Can(SecurityActionIds.Approve)
            && await CanDecide(info, userId, rights.IsAdministrator, cancellationToken))
            actions.AddRange(["approve", "reject"]);
        if (((info.Status == OrderStatus.Draft || pending) && (update || info.CreatedById == userId))
            || (info.Status == OrderStatus.Approved && !external && await Can(SecurityActionIds.Delete)))
            actions.Add("cancel");
        if (!external && rights.ScopeFor(ResourceKeys.Orders, SecurityActionIds.Create) >= ScopeIds.Team)
            actions.Add("clone");
        return actions;
    }

    // ---------- E-mail ----------

    /// <summary>Enviado depois de gravada a transição: a falha é registrada e não desfaz a decisão.</summary>
    private async Task Notify(Guid id, string subject, Func<Task<IReadOnlyList<string>>> recipients, string? reason,
        CancellationToken cancellationToken)
    {
        try
        {
            var to = await recipients();
            if (to.Count == 0)
                return;
            var order = await orders.GetMail(id, cancellationToken);
            var culture = CultureInfo.GetCultureInfo("pt-BR");
            var body = string.Join(Environment.NewLine, new[]
            {
                $"Pedido {order.Number} - {order.Title}",
                $"Evento: {order.EventDate?.ToString("dd/MM/yyyy", culture)} às {order.EventStartTime?.ToString("HH:mm", culture)}",
                $"Local: {order.Place}",
                $"Participantes: {order.Participants}",
                $"Total: {order.Total.ToString("C", culture)}",
                string.IsNullOrWhiteSpace(reason) ? "" : $"Justificativa: {reason.Trim()}",
                "",
                $"Acesse: {settings.AppUrl.TrimEnd('/')}/orders/{id}"
            });
            foreach (var recipient in to)
                await email.Send(recipient, $"[Coffee Break] {order.Number} {subject}", body, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Falha ao avisar por e-mail sobre o pedido {OrderId}.", id);
        }
    }

    private static NotFoundException NotFound() => new("Registro não encontrado.");
}
