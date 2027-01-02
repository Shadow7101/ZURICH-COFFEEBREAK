using CoffeeBreak.Domain.Interfaces.Repositories.CoffeeBreak;
using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.Entities.CoffeeBreak;
using CoffeeBreak.Domain.Model.More;
using Microsoft.EntityFrameworkCore;

namespace CoffeeBreak.Persistence.Repositories.Orders;

/// <summary>Pedidos: validações, regras de negócio e gravação. Quem pode o quê é decidido pelo serviço.</summary>
public class OrderRepository(AppDbContext context, CoffeeBreakSettings settings, TimeProvider time) : IOrdersRepository
{
    public async Task<OrderInfo?> GetInfo(Guid id, CancellationToken cancellationToken)
    {
        var row = await context.Orders.AsNoTracking()
            .Where(x => x.Id == id && !x.IsDeleted)
            .Select(x => new { x.Number, x.Status, x.CreatedById, x.UnitId, x.TeamId, x.SupplierId, x.EventDate })
            .FirstOrDefaultAsync(cancellationToken);
        return row == null
            ? null
            : new OrderInfo(id, row.Number, row.Status, row.CreatedById, row.UnitId, row.TeamId, row.SupplierId)
            {
                EventDayReached = DayReached(row.EventDate)
            };
    }

    public Task<bool> InScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken)
        => context.VisibleOrders(filter).AnyAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Guid>> IdsInScope(ScopeFilter filter, IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken)
        => await context.VisibleOrders(filter).Where(x => ids.Contains(x.Id)).Select(x => x.Id).ToListAsync(cancellationToken);

    public Task<ProductImageContent?> ProductImage(Guid productId, CancellationToken cancellationToken)
        => context.ProductImages.AsNoTracking()
            .Where(x => x.ProductId == productId && !x.Product!.IsDeleted)
            .Select(x => new ProductImageContent { Content = x.Content, ContentType = x.ContentType, UpdatedAt = x.UpdatedAt })
            .FirstOrDefaultAsync(cancellationToken);

    public Task<bool> IsTeamMember(Guid userId, Guid teamId, CancellationToken cancellationToken)
        => context.UserTeams.AnyAsync(x => x.UserId == userId && x.TeamId == teamId, cancellationToken);

    public Task<bool> TeamAllowed(ScopeFilter filter, Guid teamId, CancellationToken cancellationToken)
        => context.AllowedTeams(filter).AnyAsync(x => x.Id == teamId, cancellationToken);

    // ---------- Consultas ----------

    public async Task<PagedResult<OrderShort>> GetAll(ListQuery query, OrderListRequest filters, bool isManager,
        CancellationToken cancellationToken)
    {
        var scope = query.RequireScope();
        var items = context.VisibleOrders(scope).AsNoTracking();

        if (filters.Status is { } status)
            items = items.Where(x => x.Status == status);
        if (filters.UnitId is { } unitId)
            items = items.Where(x => x.UnitId == unitId);
        if (filters.TeamId is { } teamId)
            items = items.Where(x => x.TeamId == teamId);
        if (filters.SupplierId is { } supplierId)
            items = items.Where(x => x.SupplierId == supplierId);
        if (filters.EventFrom is { } from)
            items = items.Where(x => x.EventDate >= from);
        if (filters.EventTo is { } to)
            items = items.Where(x => x.EventDate <= to);
        if (filters.PendingMyApproval)
        {
            var userId = scope.UserId;
            // Quem administra o módulo vê aqui toda a etapa CECO, inclusive os próprios; a do fornecedor é exceção.
            items = items.Where(x =>
                (x.Status == OrderStatus.PendingCECOApproval && !context.Approvers.Any(a => a.UserId == userId)
                    && (isManager || (x.CreatedById != userId && context.UserTeams.Any(m => m.UserId == userId && m.TeamId == x.TeamId))))
                || (x.Status == OrderStatus.PendingSupplierApproval && x.CreatedById != userId
                    && context.Approvers.Any(a => a.UserId == userId && a.SupplierId == x.SupplierId)));
        }
        if (query.Term is { } term)
            items = items.Where(x => x.Number.Contains(term) || x.Title.Contains(term));

        // Sem data primeiro (rascunhos a completar); depois, dos eventos mais distantes para os mais antigos.
        return await items
            .OrderBy(x => x.EventDate == null ? 0 : 1).ThenByDescending(x => x.EventDate).ThenByDescending(x => x.Number)
            .Select(x => new OrderShort
            {
                Id = x.Id,
                Number = x.Number,
                Title = x.Title,
                Status = x.Status,
                EventDate = x.EventDate,
                EventStartTime = x.EventStartTime,
                UnitName = x.Unit!.Name,
                TeamName = x.Team!.Name,
                SupplierName = x.Supplier!.Name,
                ItemCount = x.Items.Count,
                // O rascunho acompanha o preço vigente do catálogo.
                TotalAmount = x.Status == OrderStatus.Draft ? x.Items.Sum(i => i.Quantity * i.Product!.UnitPrice) : x.TotalAmount,
                CreatedByName = x.CreatedBy!.FirstName + " " + x.CreatedBy!.LastName,
                CreatedAt = x.CreatedAt,
                RequestedAt = x.Status == OrderStatus.Draft ? x.CreatedAt : x.SubmittedAt ?? x.CreatedAt,
                Version = x.RowVersion,
                CreatedById = x.CreatedById
            })
            .ToPage(query, cancellationToken);
    }

    public async Task<OrderResponse?> Get(Guid id, CancellationToken cancellationToken)
    {
        var order = await Query().AsNoTracking()
            .Include(x => x.CreatedBy).Include(x => x.UpdatedBy)
            .Include(x => x.EventLocation!.State)
            .Include(x => x.Unit)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);
        if (order == null)
            return null;

        var draft = order.Status == OrderStatus.Draft;
        var items = order.Items
            .Select(x =>
            {
                var price = draft ? x.Product!.UnitPrice : x.UnitPrice;
                long? maximum = order.QuantityOfPerson is { } people ? (long)people * x.Product!.QuantityPerPerson : null;
                return new OrderItemResponse
                {
                    Id = x.Id,
                    ProductId = x.ProductId,
                    ProductName = x.ProductName ?? x.Product!.Name,
                    UnitOfMeasure = x.UnitOfMeasure ?? x.Product!.UnitOfMeasure,
                    Quantity = x.Quantity,
                    MaximumQuantity = draft ? maximum : null,
                    UnitPrice = price,
                    TotalPrice = price * x.Quantity,
                    Issue = draft ? ItemIssue(order, x) : null
                };
            })
            .OrderBy(x => x.ProductName).ThenBy(x => x.Id)
            .ToList();

        var issues = draft
            ? await Problems(order, cancellationToken)
            : await PendingProblems(order, cancellationToken);
        var location = order.EventLocation;

        return new OrderResponse
        {
            Id = order.Id,
            Number = order.Number,
            Title = order.Title,
            Description = order.Description,
            Status = order.Status,
            UnitId = order.UnitId,
            UnitName = order.Unit!.Name,
            TeamId = order.TeamId,
            TeamName = order.Team?.Name,
            EventLocationId = order.EventLocationId,
            EventLocationName = location?.Name,
            EventAddress = location == null ? null : Address(location),
            MaxPeople = location?.MaxPeople,
            SupplierId = order.SupplierId,
            SupplierName = order.Supplier?.Name,
            EventDate = order.EventDate,
            EventStartTime = order.EventStartTime,
            QuantityOfPerson = order.QuantityOfPerson,
            TotalAmount = draft ? items.Sum(x => x.TotalPrice) : order.TotalAmount,
            SubmittedAt = order.SubmittedAt,
            CancellationReason = order.CancellationReason,
            ClonedFromOrderId = order.ClonedFromOrderId,
            Items = items,
            Issues = issues,
            Version = order.RowVersion,
            CreatedAt = order.CreatedAt,
            CreatedByName = order.CreatedBy!.FullName,
            UpdatedAt = order.UpdatedAt,
            UpdatedByName = order.UpdatedBy?.FullName
        };
    }

    public async Task<IReadOnlyList<OrderHistoryItem>> History(Guid id, CancellationToken cancellationToken)
        => await context.OrderApprovalHistory.AsNoTracking()
            .Where(x => x.OrderId == id)
            .OrderBy(x => x.OccurredAt).ThenBy(x => x.FromStatus)
            .Select(x => new OrderHistoryItem
            {
                Action = x.Action,
                FromStatus = x.FromStatus,
                ToStatus = x.ToStatus,
                ActorName = x.ActorUser == null ? "Sistema" : x.ActorUser.FirstName + " " + x.ActorUser.LastName,
                Reason = x.Reason,
                OnBehalfOfSupplier = x.OnBehalfOfSupplier,
                OccurredAt = x.OccurredAt
            })
            .ToListAsync(cancellationToken);

    // ---------- Rascunho ----------

    public async Task<Guid> Create(OrderRequest request, Guid userId, CancellationToken cancellationToken)
    {
        var order = await NewOrder(userId, cancellationToken);
        order.UnitId = request.UnitId!.Value;
        await context.Units.Require(x => x.Id == order.UnitId && !x.IsDeleted && x.IsActive, "Unidade inexistente ou desabilitada.", cancellationToken);
        await ApplyHeader(order, request, unitChanged: false, cancellationToken);

        context.Orders.Add(order);
        await context.SaveChangesAsync(cancellationToken);
        return order.Id;
    }

    public async Task Update(Guid id, OrderRequest request, Guid userId, CancellationToken cancellationToken)
    {
        var order = await Draft(id, request.Version, cancellationToken);
        var unitId = request.UnitId!.Value;
        var unitChanged = order.UnitId != unitId;
        if (unitChanged)
        {
            await context.Units.Require(x => x.Id == unitId && !x.IsDeleted && x.IsActive, "Unidade inexistente ou desabilitada.", cancellationToken);
            order.UnitId = unitId;
        }
        await ApplyHeader(order, request, unitChanged, cancellationToken);
        await Save(order, userId, cancellationToken);
    }

    public async Task AddItem(Guid id, OrderItemRequest request, Guid userId, CancellationToken cancellationToken)
    {
        var order = await Draft(id, request.Version, cancellationToken);
        if (order.SupplierId == null)
            throw new BusinessException("Escolha o fornecedor antes de adicionar produtos.");

        var product = await context.Products.FirstOrDefaultAsync(x => x.Id == request.ProductId && !x.IsDeleted, cancellationToken)
            ?? throw new BusinessException("Produto inexistente.");
        await EnsureAvailable(order, product, cancellationToken);

        var item = order.Items.FirstOrDefault(x => x.ProductId == product.Id);
        var quantity = (long)(item?.Quantity ?? 0) + request.Quantity;
        EnsureWithinLimit(order, product, quantity);

        if (item == null)
        {
            item = new OrderItem
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                ProductId = product.Id,
                Product = product,
                CreatedAt = Now,
                CreatedById = userId
            };
            context.OrderItems.Add(item);
        }
        item.Quantity = (int)quantity;
        await Save(order, userId, cancellationToken);
    }

    public async Task ChangeItem(Guid id, Guid itemId, OrderItemChange request, Guid userId, CancellationToken cancellationToken)
    {
        var order = await Draft(id, request.Version, cancellationToken);
        var item = order.Items.FirstOrDefault(x => x.Id == itemId) ?? throw new NotFoundException("Item não encontrado.");
        await EnsureAvailable(order, item.Product!, cancellationToken);
        EnsureWithinLimit(order, item.Product!, request.Quantity);
        item.Quantity = request.Quantity;
        await Save(order, userId, cancellationToken);
    }

    public async Task RemoveItem(Guid id, Guid itemId, byte[]? version, Guid userId, CancellationToken cancellationToken)
    {
        var order = await Draft(id, version, cancellationToken);
        var item = order.Items.FirstOrDefault(x => x.Id == itemId) ?? throw new NotFoundException("Item não encontrado.");
        order.Items.Remove(item);
        context.OrderItems.Remove(item);
        await Save(order, userId, cancellationToken);
    }

    // ---------- Transições ----------

    public async Task Submit(Guid id, byte[]? version, Guid userId, CancellationToken cancellationToken)
    {
        var order = await Draft(id, version, cancellationToken);
        var problems = await Problems(order, cancellationToken);
        if (problems.Count > 0)
            throw new BusinessException(string.Join(" ", problems));

        foreach (var item in order.Items)
        {
            item.UnitPrice = item.Product!.UnitPrice;
            item.TotalPrice = item.UnitPrice * item.Quantity;
            item.ProductName = item.Product.Name;
            item.UnitOfMeasure = item.Product.UnitOfMeasure;
        }
        order.TotalAmount = order.Items.Sum(x => x.TotalPrice);
        order.SubmittedAt = Now;
        Move(order, OrderStatus.PendingCECOApproval, ApprovalAction.Submit, null, userId);
        await Save(order, userId, cancellationToken);
    }

    public async Task Decide(Guid id, bool approve, string? reason, bool isManager, bool onBehalf, byte[]? version,
        Guid userId, CancellationToken cancellationToken)
    {
        var order = await Load(id, version, cancellationToken);
        var ceco = order.Status == OrderStatus.PendingCECOApproval;
        if (!ceco && order.Status != OrderStatus.PendingSupplierApproval)
            throw InvalidStatus();

        onBehalf &= !ceco;
        if (approve)
        {
            if (ceco && TooLateForCeco(order))
                throw new BusinessException("Faltam menos de 24 horas para o evento: o pedido não pode mais receber a aprovação CECO.");
            if (!ceco && !isManager && EventPassed(order))
                throw new BusinessException("A data do evento já passou. Rejeite ou cancele o pedido.");
            Move(order, ceco ? OrderStatus.PendingSupplierApproval : OrderStatus.Approved,
                ceco ? ApprovalAction.ApproveCeco : ApprovalAction.ApproveSupplier,
                onBehalf ? Reason(reason) : Text.Clean(reason), userId, onBehalf);
        }
        else
            Move(order, OrderStatus.Rejected, ApprovalAction.Reject, Reason(reason), userId, onBehalf);

        await Save(order, userId, cancellationToken);
    }

    public async Task Receive(Guid id, string? note, byte[]? version, Guid userId, CancellationToken cancellationToken)
    {
        var order = await Load(id, version, cancellationToken);
        if (order.Status != OrderStatus.Approved)
            throw InvalidStatus();
        if (!DayReached(order.EventDate))
            throw new BusinessException("O recebimento só pode ser confirmado a partir da data do evento.");

        Move(order, OrderStatus.Received, ApprovalAction.Receive, Text.Clean(note), userId);
        await Save(order, userId, cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> CancelExpired(string reason, CancellationToken cancellationToken)
    {
        var limit = DateOnly.FromDateTime(LocalNow + OrderRules.CecoDeadline);
        var candidates = await context.Orders.AsNoTracking()
            .Where(x => !x.IsDeleted && x.Status == OrderStatus.PendingCECOApproval && x.EventDate <= limit)
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var cancelled = new List<Guid>();
        foreach (var id in candidates)
        {
            context.ChangeTracker.Clear();
            var order = await context.Orders.FirstAsync(x => x.Id == id, cancellationToken);
            if (order.Status != OrderStatus.PendingCECOApproval || !TooLateForCeco(order))
                continue;

            order.CancellationReason = reason;
            order.CancelledAt = order.UpdatedAt = Now;
            order.CancelledById = order.UpdatedById = null;
            Move(order, OrderStatus.Cancelled, ApprovalAction.Cancel, reason, userId: null);
            try
            {
                await context.SaveChangesAsync(cancellationToken);
                cancelled.Add(id);
            }
            catch (DbUpdateConcurrencyException)
            {
                // Alguém decidiu o pedido agora: a próxima verificação confere de novo.
            }
        }
        return cancelled;
    }

    public async Task Cancel(Guid id, string? reason, byte[]? version, Guid userId, CancellationToken cancellationToken)
    {
        var order = await Load(id, version, cancellationToken);
        if (order.Status is OrderStatus.Received or OrderStatus.Rejected or OrderStatus.Cancelled)
            throw InvalidStatus();

        order.CancellationReason = Reason(reason);
        order.CancelledAt = Now;
        order.CancelledById = userId;
        Move(order, OrderStatus.Cancelled, ApprovalAction.Cancel, order.CancellationReason, userId);
        await Save(order, userId, cancellationToken);
    }

    public async Task<Guid> Clone(Guid id, ScopeFilter placement, CancellationToken cancellationToken)
    {
        var source = await Query().AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Pedido não encontrado.");

        var order = await NewOrder(placement.UserId, cancellationToken);
        order.ClonedFromOrderId = source.Id;
        order.Title = source.Title;
        order.Description = source.Description;
        order.UnitId = source.UnitId;
        order.TeamId = source.TeamId is { } teamId && await TeamAllowed(placement, teamId, cancellationToken) ? teamId : null;
        order.EventLocationId = source.EventLocation is { IsDeleted: false } ? source.EventLocationId : null;
        order.SupplierId = source.Supplier is { IsDeleted: false } ? source.SupplierId : null;
        order.EventDate = source.EventDate;
        order.EventStartTime = source.EventStartTime;
        order.QuantityOfPerson = source.QuantityOfPerson;
        context.Orders.Add(order);

        if (order.SupplierId != null)
            foreach (var item in source.Items)
                context.OrderItems.Add(new OrderItem
                {
                    Id = Guid.NewGuid(),
                    OrderId = order.Id,
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = item.Product!.UnitPrice,
                    TotalPrice = item.Product.UnitPrice * item.Quantity,
                    CreatedAt = order.CreatedAt,
                    CreatedById = order.CreatedById
                });
        order.TotalAmount = order.SupplierId == null ? 0 : source.Items.Sum(x => x.Product!.UnitPrice * x.Quantity);

        await context.SaveChangesAsync(cancellationToken);
        return order.Id;
    }

    // ---------- E-mails ----------

    public async Task<IReadOnlyList<string>> ApproverEmails(Guid id, OrderStatus step, CancellationToken cancellationToken)
    {
        var order = await context.Orders.AsNoTracking().FirstAsync(x => x.Id == id, cancellationToken);
        var approvers = step == OrderStatus.PendingCECOApproval
            ? CecoApprovers(order.TeamId, order.CreatedById)
            : SupplierApprovers(order.SupplierId, order.CreatedById);
        return await approvers.Select(x => x.Email).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> SupplierEmails(Guid id, CancellationToken cancellationToken)
        => await context.Approvers
            .Where(a => !a.User!.IsDeleted && a.User.IsActive && context.Orders.Any(o => o.Id == id && o.SupplierId == a.SupplierId))
            .Select(a => a.User!.Email)
            .ToListAsync(cancellationToken);

    public Task<OrderMail> GetMail(Guid id, CancellationToken cancellationToken)
        => context.Orders.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new OrderMail(x.Number, x.Title, x.EventDate, x.EventStartTime,
                x.EventLocation == null ? null : x.EventLocation.Name + ", " + x.EventLocation.Location + ", "
                    + x.EventLocation.Number + ", " + x.EventLocation.City + "/" + x.EventLocation.State!.Code,
                x.QuantityOfPerson, x.TotalAmount, x.CreatedBy!.Email))
            .FirstAsync(cancellationToken);

    // ---------- Listas de seleção ----------

    public async Task<IReadOnlyList<OrderOption>> UnitOptions(ScopeFilter filter, CancellationToken cancellationToken)
        => await context.AllowedUnits(filter).OrderBy(x => x.Name)
            .Select(x => new OrderOption { Id = x.Id, Name = x.Name, IsActive = x.IsActive }).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<OrderOption>> TeamOptions(ScopeFilter filter, Guid unitId, CancellationToken cancellationToken)
        => await context.AllowedTeams(filter).Where(x => x.UnitId == unitId).OrderBy(x => x.Name)
            .Select(x => new OrderOption { Id = x.Id, Name = x.Name, IsActive = x.IsActive }).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LocationOption>> LocationOptions(ScopeFilter filter, Guid unitId,
        CancellationToken cancellationToken)
        => await context.VisibleEventLocations(filter)
            .Where(x => x.UnitId == unitId && x.IsActive)
            .OrderBy(x => x.Name)
            .Select(x => new LocationOption
            {
                Id = x.Id,
                Name = x.Name,
                Address = x.Location + ", " + x.Number + " - " + x.City + "/" + x.State!.Code,
                MaxPeople = x.MaxPeople
            })
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<OrderOption>> SupplierOptions(ScopeFilter filter, Guid unitId,
        CancellationToken cancellationToken)
    {
        if (!await context.AllowedUnits(filter).AnyAsync(x => x.Id == unitId, cancellationToken))
            return [];
        return await context.Suppliers
            .Where(x => !x.IsDeleted && x.IsActive && context.SupplierUnits.Any(u => u.SupplierId == x.Id && u.UnitId == unitId))
            .OrderBy(x => x.Name)
            .Select(x => new OrderOption { Id = x.Id, Name = x.Name })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProductOption>> ProductOptions(Guid supplierId, string? search,
        CancellationToken cancellationToken)
    {
        var products = context.Products.Where(x => !x.IsDeleted && x.IsActive && x.SupplierId == supplierId
            && x.Supplier!.IsActive && !x.Supplier.IsDeleted);
        if (!string.IsNullOrWhiteSpace(search))
            products = products.Where(x => x.Name.Contains(search.Trim()));
        return await products.OrderBy(x => x.Name).Take(PageRequest.MaxPageSize)
            .Select(x => new ProductOption
            {
                Id = x.Id,
                Name = x.Name,
                UnitPrice = x.UnitPrice,
                QuantityPerPerson = x.QuantityPerPerson,
                UnitOfMeasure = x.UnitOfMeasure,
                ImageVersion = x.Image == null ? null : x.Image.UpdatedAt
            })
            .ToListAsync(cancellationToken);
    }

    // ---------- Apoio ----------

    private DateTime Now => time.GetUtcNow().UtcDateTime;

    /// <summary>Data e hora atuais no fuso dos eventos.</summary>
    private DateTime LocalNow
        => TimeZoneInfo.ConvertTimeFromUtc(Now, TimeZoneInfo.FindSystemTimeZoneById(settings.TimeZone));

    private bool EventPassed(Order order)
        => order.EventDate is { } date && date.ToDateTime(order.EventStartTime ?? TimeOnly.MinValue) <= LocalNow;

    private bool DayReached(DateOnly? eventDate)
        => eventDate <= DateOnly.FromDateTime(LocalNow);

    private bool TooLateForCeco(Order order)
        => order.EventDate is { } date
            && date.ToDateTime(order.EventStartTime ?? TimeOnly.MinValue) - LocalNow < OrderRules.CecoDeadline;

    private IQueryable<Order> Query()
        => context.Orders
            .Include(x => x.Team).Include(x => x.EventLocation).Include(x => x.Supplier)
            .Include(x => x.Items).ThenInclude(x => x.Product);

    private async Task<Order> Load(Guid id, byte[]? version, CancellationToken cancellationToken)
    {
        var order = await Query().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken)
            ?? throw new NotFoundException("Pedido não encontrado.");
        order.EnsureVersion(version);
        return order;
    }

    private async Task<Order> Draft(Guid id, byte[]? version, CancellationToken cancellationToken)
    {
        var order = await Load(id, version, cancellationToken);
        return order.Status == OrderStatus.Draft ? order : throw InvalidStatus();
    }

    /// <summary>Grava o pedido. Tocar no pedido muda a versão mesmo quando só os itens mudaram.</summary>
    private async Task Save(Order order, Guid userId, CancellationToken cancellationToken)
    {
        if (order.Status == OrderStatus.Draft)
        {
            foreach (var item in order.Items)
            {
                item.UnitPrice = item.Product!.UnitPrice;
                item.TotalPrice = item.UnitPrice * item.Quantity;
            }
            order.TotalAmount = order.Items.Sum(x => x.TotalPrice);
        }
        order.UpdatedAt = Now;
        order.UpdatedById = userId;
        // Só os itens que de fato mudaram (quantidade, preço ou dados copiados na submissão).
        foreach (var entry in context.ChangeTracker.Entries<OrderItem>().Where(x => x.State == EntityState.Modified))
        {
            entry.Entity.UpdatedAt = order.UpdatedAt;
            entry.Entity.UpdatedById = userId;
        }
        await context.SaveChangesAsync(cancellationToken);
    }

    private async Task<Order> NewOrder(Guid userId, CancellationToken cancellationToken)
    {
        var sequence = await context.Database.SqlQueryRaw<int>("SELECT NEXT VALUE FOR OrderNumbers AS [Value]")
            .ToListAsync(cancellationToken);
        return new Order
        {
            Id = Guid.NewGuid(),
            Number = OrderRules.FormatNumber(LocalNow.Year, sequence[0]),
            CreatedAt = Now,
            CreatedById = userId
        };
    }

    private async Task ApplyHeader(Order order, OrderRequest request, bool unitChanged, CancellationToken cancellationToken)
    {
        order.Title = request.Title.Trim();
        order.Description = Text.Clean(request.Description);
        order.EventDate = request.EventDate;
        order.EventStartTime = request.EventStartTime;
        order.QuantityOfPerson = request.QuantityOfPerson;

        // Ao trocar a unidade, o que não pertence à nova é descartado; sem troca, é recusado.
        var teamId = request.TeamId;
        if (teamId != null && !await context.Teams.AnyAsync(x => x.Id == teamId && x.UnitId == order.UnitId && !x.IsDeleted, cancellationToken))
            teamId = unitChanged ? null : throw new BusinessException("A equipe não pertence à unidade do pedido.");
        // A que o pedido já usava continua valendo.
        if (teamId != null && teamId != order.TeamId
            && !await context.Teams.AnyAsync(x => x.Id == teamId && x.IsActive, cancellationToken))
            throw new BusinessException("A equipe está desabilitada.");
        order.TeamId = teamId;

        var locationId = request.EventLocationId;
        if (locationId != null && (locationId != order.EventLocationId || unitChanged)
            && !await context.EventLocations.AnyAsync(x => x.Id == locationId && x.UnitId == order.UnitId && !x.IsDeleted && x.IsActive, cancellationToken))
            locationId = unitChanged ? null : throw new BusinessException("O local não está disponível para a unidade do pedido.");
        if (locationId != order.EventLocationId)
            order.EventLocation = null;
        order.EventLocationId = locationId;

        var supplierId = request.SupplierId;
        if (supplierId != null && (supplierId != order.SupplierId || unitChanged) && !await Serves(supplierId.Value, order.UnitId, cancellationToken))
            supplierId = unitChanged ? null : throw new BusinessException("O fornecedor não atende esta unidade.");

        if (supplierId != order.SupplierId)
        {
            context.OrderItems.RemoveRange(order.Items);
            order.Items.Clear();
            order.Supplier = null;
            order.SupplierId = supplierId;
        }
    }

    private Task<bool> Serves(Guid supplierId, Guid unitId, CancellationToken cancellationToken)
        => context.SupplierUnits.AnyAsync(x => x.SupplierId == supplierId && x.UnitId == unitId
            && !x.Supplier!.IsDeleted && x.Supplier.IsActive, cancellationToken);

    private async Task EnsureAvailable(Order order, Product product, CancellationToken cancellationToken)
    {
        if (product.IsDeleted || !product.IsActive || product.SupplierId != order.SupplierId
            || !await Serves(product.SupplierId, order.UnitId, cancellationToken))
            throw new BusinessException($"O produto {product.Name} não está disponível.");
    }

    private static void EnsureWithinLimit(Order order, Product product, long quantity)
    {
        if (quantity > 100_000)
            throw new BusinessException("Quantidade acima do permitido.");
        if (order.QuantityOfPerson is { } people && !OrderRules.IsValidQuantity(people, product.QuantityPerPerson, (int)quantity))
            throw new BusinessException(LimitMessage(product, people));
    }

    private static string LimitMessage(Product product, int people)
        => $"{product.Name}: o máximo para {people} participantes é {(long)people * product.QuantityPerPerson}.";

    private static string? ItemIssue(Order order, OrderItem item)
    {
        var product = item.Product!;
        if (product.IsDeleted || !product.IsActive || product.SupplierId != order.SupplierId)
            return $"O produto {product.Name} não está disponível.";
        return order.QuantityOfPerson is { } people && !OrderRules.IsValidQuantity(people, product.QuantityPerPerson, item.Quantity)
            ? LimitMessage(product, people)
            : null;
    }

    /// <summary>Tudo o que impede a submissão de um rascunho, de uma vez.</summary>
    private async Task<List<string>> Problems(Order order, CancellationToken cancellationToken)
    {
        var problems = new List<string>();
        var missing = new List<string>();
        if (order.TeamId == null) missing.Add("equipe");
        if (order.EventLocationId == null) missing.Add("local");
        if (order.SupplierId == null) missing.Add("fornecedor");
        if (order.EventDate == null) missing.Add("data");
        if (order.EventStartTime == null) missing.Add("hora");
        if (order.QuantityOfPerson == null) missing.Add("participantes");
        if (order.Items.Count == 0) missing.Add("ao menos um item");
        if (missing.Count > 0)
            problems.Add($"Informe {string.Join(", ", missing)}.");

        if (order.EventDate is { } date)
        {
            var today = DateOnly.FromDateTime(LocalNow);
            var holidays = await context.Holidays.Where(x => !x.IsDeleted && x.IsActive && x.Date > today)
                .Select(x => x.Date).ToListAsync(cancellationToken);
            var earliest = OrderRules.EarliestEventDate(today, settings.MinimumBusinessDays, holidays.ToHashSet());
            if (date < earliest)
                problems.Add($"A data mínima para este pedido é {earliest:dd/MM/yyyy}.");
        }

        if (order.TeamId is { } teamId)
        {
            if (!await context.Teams.AnyAsync(x => x.Id == teamId && x.UnitId == order.UnitId && !x.IsDeleted, cancellationToken))
                problems.Add("A equipe não está disponível.");
            else if (!await CecoApprovers(teamId, order.CreatedById).AnyAsync(cancellationToken))
                problems.Add("A equipe não tem outro usuário que possa aprovar.");
        }

        if (order.EventLocationId is { } locationId)
        {
            var location = await context.EventLocations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == locationId, cancellationToken);
            if (location == null || location.IsDeleted || !location.IsActive || location.UnitId != order.UnitId)
                problems.Add("O local não está disponível.");
            else if (order.QuantityOfPerson > location.MaxPeople)
                problems.Add($"O local comporta até {location.MaxPeople} pessoas.");
        }

        if (order.SupplierId is { } supplierId)
        {
            if (!await Serves(supplierId, order.UnitId, cancellationToken))
                problems.Add("O fornecedor não atende esta unidade ou está inativo.");
            else if (!await SupplierApprovers(supplierId, order.CreatedById).AnyAsync(cancellationToken))
                problems.Add("O fornecedor não tem usuário que possa aprovar.");
        }

        problems.AddRange(order.Items.Select(x => ItemIssue(order, x)).OfType<string>());
        return problems;
    }

    private async Task<List<string>> PendingProblems(Order order, CancellationToken cancellationToken)
    {
        var problems = new List<string>();
        var approvers = order.Status switch
        {
            OrderStatus.PendingCECOApproval => CecoApprovers(order.TeamId, order.CreatedById),
            OrderStatus.PendingSupplierApproval => SupplierApprovers(order.SupplierId, order.CreatedById),
            _ => null
        };
        if (approvers == null)
            return problems;
        if (order.Status == OrderStatus.PendingCECOApproval && TooLateForCeco(order))
            problems.Add("Faltam menos de 24 horas para o evento: o pedido será cancelado automaticamente.");
        else if (order.Status == OrderStatus.PendingSupplierApproval && EventPassed(order))
            problems.Add("A data do evento já passou. Só o Administrador ou o Facilities ainda podem aprovar.");
        if (!await approvers.AnyAsync(cancellationToken))
            problems.Add("Não há usuário disponível para aprovar esta etapa.");
        return problems;
    }

    /// <summary>Usuários ativos, que não sejam o criador nem o Administrador, com o direito de Aprovar pedidos.</summary>
    private IQueryable<Domain.Model.Entities.Security.User> Approvers(Guid creatorId, int minimumScope)
    {
        var roles = context.Privileges
            .Where(p => !p.IsDeleted && p.IsActive && p.SecurityActionId == SecurityActionIds.Approve && p.ScopeId >= minimumScope
                && p.Resource!.Url == ResourceKeys.Orders && !p.Resource.IsDeleted && p.Resource.IsActive
                && p.Resource.IsFeatureEnabled && !p.Resource.Module!.IsDeleted && p.Resource.Module.IsActive)
            .Select(p => p.RoleId);
        return context.Users.Where(u => !u.IsDeleted && u.IsActive && u.Id != creatorId
            && context.UserRoles.Any(r => r.UserId == u.Id && !r.Role!.IsDeleted && r.Role.IsActive && roles.Contains(r.RoleId))
            // Administrador e Facilities não contam como o aprovador que a submissão exige.
            && !context.UserRoles.Any(r => r.UserId == u.Id
                && (r.RoleId == ProtectedAccounts.AdministratorRoleId || r.RoleId == ProtectedAccounts.FacilitiesRoleId)));
    }

    private IQueryable<Domain.Model.Entities.Security.User> CecoApprovers(Guid? teamId, Guid creatorId)
        => Approvers(creatorId, ScopeIds.Team).Where(u => context.UserTeams.Any(m => m.UserId == u.Id && m.TeamId == teamId)
            && !context.Approvers.Any(a => a.UserId == u.Id));

    private IQueryable<Domain.Model.Entities.Security.User> SupplierApprovers(Guid? supplierId, Guid creatorId)
        => Approvers(creatorId, ScopeIds.Own).Where(u => context.Approvers.Any(a => a.UserId == u.Id && a.SupplierId == supplierId));

    private void Move(Order order, OrderStatus target, ApprovalAction action, string? reason, Guid? userId,
        bool onBehalf = false)
    {
        context.OrderApprovalHistory.Add(new OrderApprovalHistory
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            Action = action,
            FromStatus = order.Status,
            ToStatus = target,
            ActorUserId = userId,
            Reason = reason,
            OnBehalfOfSupplier = onBehalf,
            OccurredAt = Now
        });
        order.Status = target;
    }

    private static string Reason(string? value)
    {
        var reason = value?.Trim() ?? string.Empty;
        return reason.Length is >= 10 and <= 255 ? reason : throw new BusinessException("Informe a justificativa (10 a 255 caracteres).");
    }

    private static BusinessException InvalidStatus() => new("O pedido não permite esta operação no status atual.");

    private static string Address(EventLocation x)
        => $"{x.Location}, {x.Number}{(x.Complement == null ? "" : $", {x.Complement}")} - {x.City}/{x.State?.Code}";
}
