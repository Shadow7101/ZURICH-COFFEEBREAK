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

public record OrderPdf(string FileName, byte[] Content);

/// <summary>
/// Pedidos não seguem a cadeia de CRUD: cada operação tem a própria regra de autorização. A autorização não é cacheada.
/// </summary>
public class OrderService(
    IOrdersRepository orders, ICoffeeBreakAccess access, Authorizer authorizer, DataCache cache,
    IEmailSender email, CoffeeBreakSettings settings, TimeProvider time, ILogger<OrderService> logger)
{
    private const string OwnOrder = "Você não pode aprovar ou rejeitar um pedido que criou.";
    private const string Expired = "Cancelado automaticamente: faltavam menos de 24 horas para o evento "
        + "e o pedido não havia recebido a aprovação CECO.";

    // ---------- Consultas ----------

    public async Task<PagedResult<OrderShort>> GetAll(OrderListRequest request, Guid userId, CancellationToken cancellationToken)
    {
        var permission = await Require(userId, SecurityActionIds.List, cancellationToken);
        var query = new ListQuery(request.Page, request.PageSize, request.Search)
        { Sort = request.Sort, Descending = request.Descending, Scope = permission.ToFilter() };
        var manager = await IsManager(userId, permission.IsAdministrator, cancellationToken);
        var page = await orders.GetAll(query, request, manager, cancellationToken);
        await FillListActions(page.Items, userId, manager, cancellationToken);
        return page;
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

    /// <summary>PDF do pedido, para quem pode consultá-lo. O rascunho ainda pode mudar e não é emitido.</summary>
    public async Task<OrderPdf> Pdf(Guid id, Guid userId, CancellationToken cancellationToken)
    {
        await EnsureReadable(id, userId, cancellationToken);
        var order = await orders.Get(id, cancellationToken) ?? throw NotFound();
        if (order.Status == OrderStatus.Draft)
            throw new BusinessException("Envie o pedido para aprovação antes de gerar o PDF.");

        var zone = TimeZoneInfo.FindSystemTimeZoneById(settings.TimeZone);
        DateTime Local(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone);
        var history = await orders.History(id, cancellationToken);
        foreach (var entry in history)
            entry.OccurredAt = Local(entry.OccurredAt);
        var content = OrderPdfDocument.Render(order, history, Local(order.CreatedAt), Local(time.GetUtcNow().UtcDateTime));
        return new OrderPdf($"{order.Number}.pdf", content);
    }

    // ---------- Rascunho ----------

    public async Task<Guid> Create(OrderRequest request, Guid userId, CancellationToken cancellationToken)
    {
        var permission = await Require(userId, SecurityActionIds.Create, cancellationToken);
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
        var permission = await Require(userId, SecurityActionIds.Create, cancellationToken);
        await EnsureInternal(userId, cancellationToken);
        var info = await orders.GetInfo(id, cancellationToken) ?? throw NotFound();
        await EnsurePlacement(permission, info.UnitId, null, cancellationToken);
        return await cache.Write(() => orders.Clone(id, PlacementFilter(permission.ToFilter()), cancellationToken));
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
        var manager = await IsManager(userId, permission.IsAdministrator, cancellationToken);
        if (info.CreatedById == userId && !manager)
            throw new ForbiddenException(OwnOrder);
        if (info.Status is OrderStatus.PendingCECOApproval or OrderStatus.PendingSupplierApproval)
            Authorizer.Ensure(await CanDecide(info, userId, manager, cancellationToken));
        var onBehalf = await OnBehalf(info, userId, cancellationToken);

        await cache.Write(() => orders.Decide(id, approve, reason, manager, onBehalf, version, userId, cancellationToken));

        var creator = async () => (IReadOnlyList<string>)[(await orders.GetMail(id, cancellationToken)).CreatorEmail];
        if (!approve)
            await Notify(id, "foi rejeitado", creator, reason, cancellationToken);
        else if (info.Status == OrderStatus.PendingCECOApproval)
            await Notify(id, "aguarda aprovação do fornecedor",
                () => orders.ApproverEmails(id, OrderStatus.PendingSupplierApproval, cancellationToken), null, cancellationToken);
        else
            await Notify(id, "foi aprovado", creator, null, cancellationToken);
    }

    public async Task Receive(Guid id, string? note, byte[]? version, Guid userId, CancellationToken cancellationToken)
    {
        var permission = await Require(userId, SecurityActionIds.Receive, cancellationToken);
        await EnsureInternal(userId, cancellationToken);
        permission.EnsureReachable(await orders.InScope(permission.ToFilter(), id, cancellationToken));
        await cache.Write(() => orders.Receive(id, note, version, userId, cancellationToken));
        await Notify(id, "foi recebido",
            async () => [(await orders.GetMail(id, cancellationToken)).CreatorEmail], null, cancellationToken);
    }

    /// <summary>Chamado pelo serviço de fundo: não há usuário.</summary>
    public async Task CancelExpired(CancellationToken cancellationToken)
    {
        var cancelled = await cache.Write(() => orders.CancelExpired(Expired, cancellationToken));
        foreach (var id in cancelled)
            await Notify(id, "foi cancelado automaticamente", async () =>
            [
                (await orders.GetMail(id, cancellationToken)).CreatorEmail,
                .. await orders.ApproverEmails(id, OrderStatus.PendingCECOApproval, cancellationToken)
            ], Expired, cancellationToken);
    }

    public async Task Cancel(Guid id, string? reason, byte[]? version, Guid userId, CancellationToken cancellationToken)
    {
        var permission = await Require(userId, SecurityActionIds.Read, cancellationToken);
        await EnsureInternal(userId, cancellationToken);
        permission.EnsureReachable(await orders.InScope(permission.ToFilter(), id, cancellationToken));
        var info = await orders.GetInfo(id, cancellationToken) ?? throw NotFound();
        // O autor cancela até a aprovação; depois dela, só quem administra o módulo.
        Authorizer.Ensure((info.CreatedById == userId && info.Status != OrderStatus.Approved)
            || await IsManager(userId, permission.IsAdministrator, cancellationToken));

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

    public async Task<ProductImageContent> ProductImage(Guid productId, Guid userId, CancellationToken cancellationToken)
    {
        await Placement(userId, cancellationToken);
        return await orders.ProductImage(productId, cancellationToken) ?? throw new NotFoundException("Imagem não encontrada.");
    }

    // ---------- Autorização ----------

    private Task<Permission> Require(Guid userId, int action, CancellationToken cancellationToken)
        => authorizer.Require(userId, ResourceKeys.Orders, action, cancellationToken);

    private async Task<ScopeFilter> Placement(Guid userId, CancellationToken cancellationToken)
    {
        var permission = await Require(userId, SecurityActionIds.Create, cancellationToken);
        await EnsureInternal(userId, cancellationToken);
        return PlacementFilter(permission.ToFilter());
    }

    /// <summary>
    /// Onde o pedido pode ser colocado. O escopo Próprio não aponta unidade nenhuma, por isso vale como Equipe:
    /// quem tem o direito de criar cria (e clona) ao menos nas próprias equipes.
    /// </summary>
    private static ScopeFilter PlacementFilter(ScopeFilter filter)
        => filter with { Scope = Math.Max(filter.Scope, ScopeIds.Team) };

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
        Authorizer.Ensure(await access.UnitAllowed(PlacementFilter(permission.ToFilter()), unitId, cancellationToken));
        if (teamId is { } team)
            Authorizer.Ensure(await orders.TeamAllowed(PlacementFilter(permission.ToFilter()), team, cancellationToken));
    }

    /// <summary>O Administrador e o Facilities administram o módulo Coffee Break.</summary>
    private async Task<bool> IsManager(Guid userId, bool isAdministrator, CancellationToken cancellationToken)
        => isAdministrator || await access.IsFacilities(userId, cancellationToken);

    /// <summary>
    /// CECO: alguém da equipe do pedido. Fornecedor: alguém vinculado a ele. Quem administra o módulo decide as duas.
    /// </summary>
    private async Task<bool> CanDecide(OrderInfo info, Guid userId, bool isManager, CancellationToken cancellationToken)
    {
        if (info.Status == OrderStatus.PendingCECOApproval)
            return !await access.IsSupplierUser(userId, cancellationToken)
                && (isManager || (info.TeamId is { } teamId && await orders.IsTeamMember(userId, teamId, cancellationToken)));

        return isManager
            || (info.SupplierId is { } supplierId && await access.IsLinkedToSupplier(userId, supplierId, cancellationToken));
    }

    private async Task<bool> OnBehalf(OrderInfo info, Guid userId, CancellationToken cancellationToken)
        => info.Status == OrderStatus.PendingSupplierApproval && info.SupplierId is { } supplierId
            && !await access.IsLinkedToSupplier(userId, supplierId, cancellationToken);

    private async Task<List<string>> AllowedActions(OrderInfo info, Guid userId, CancellationToken cancellationToken)
    {
        var rights = await authorizer.Repository.GetAccess(userId, cancellationToken);
        var actions = new List<string>();
        if (rights == null)
            return actions;

        async Task<bool> Can(int action)
        {
            var scope = rights.ScopeFor(ResourceKeys.Orders, action);
            return scope >= ScopeIds.Own && await orders.InScope(new ScopeFilter(userId, scope), info.Id, cancellationToken);
        }

        var external = await access.IsSupplierUser(userId, cancellationToken);
        var pending = info.Status is OrderStatus.PendingCECOApproval or OrderStatus.PendingSupplierApproval;
        var update = !external && await Can(SecurityActionIds.Update);

        if (info.Status == OrderStatus.Draft && update)
            actions.AddRange(["edit", "submit"]);
        var manager = await IsManager(userId, rights.IsAdministrator, cancellationToken);
        if (pending && (info.CreatedById != userId || manager) && await Can(SecurityActionIds.Approve)
            && await CanDecide(info, userId, manager, cancellationToken))
        {
            actions.AddRange(["approve", "reject"]);
            // A tela pede a justificativa de quem decide no lugar do fornecedor.
            if (await OnBehalf(info, userId, cancellationToken))
                actions.Add("onBehalf");
        }
        if (!external && await Can(SecurityActionIds.Read) && MayCancel(info.Status, info.CreatedById == userId, manager))
            actions.Add("cancel");
        if (info.Status == OrderStatus.Approved && info.EventDayReached && !external && await Can(SecurityActionIds.Receive))
            actions.Add("receive");
        // Clonar cria um pedido na unidade da origem: o botão só aparece se ela estiver ao alcance.
        var create = rights.ScopeFor(ResourceKeys.Orders, SecurityActionIds.Create);
        if (!external && create >= ScopeIds.Own && (rights.IsAdministrator
            || await access.UnitAllowed(PlacementFilter(new ScopeFilter(userId, create)), info.UnitId, cancellationToken)))
            actions.Add("clone");
        return actions;
    }

    private static bool MayCancel(OrderStatus status, bool isCreator, bool isManager)
        => status is OrderStatus.Draft or OrderStatus.PendingCECOApproval or OrderStatus.PendingSupplierApproval
            ? isManager || isCreator
            : status == OrderStatus.Approved && isManager;

    /// <summary>
    /// As ações da listagem, com as mesmas regras de <see cref="AllowedActions"/>, mas com o alcance consultado
    /// uma vez para a página inteira.
    /// </summary>
    private async Task FillListActions(IEnumerable<OrderShort> items, Guid userId, bool isManager,
        CancellationToken cancellationToken)
    {
        var rights = await authorizer.Repository.GetAccess(userId, cancellationToken);
        if (rights == null || await access.IsSupplierUser(userId, cancellationToken))
            return;
        var list = items.ToList();
        var ids = list.Select(x => x.Id).ToList();

        async Task<HashSet<Guid>> Reachable(int action)
        {
            var scope = rights.ScopeFor(ResourceKeys.Orders, action);
            return scope >= ScopeIds.Own
                ? [.. await orders.IdsInScope(new ScopeFilter(userId, scope), ids, cancellationToken)]
                : [];
        }

        var updatable = await Reachable(SecurityActionIds.Update);
        var readable = await Reachable(SecurityActionIds.Read);
        foreach (var order in list)
        {
            if (order.Status == OrderStatus.Draft && updatable.Contains(order.Id))
                order.AllowedActions.AddRange(["edit", "submit"]);
            if (readable.Contains(order.Id) && MayCancel(order.Status, order.CreatedById == userId, isManager))
                order.AllowedActions.Add("cancel");
        }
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
