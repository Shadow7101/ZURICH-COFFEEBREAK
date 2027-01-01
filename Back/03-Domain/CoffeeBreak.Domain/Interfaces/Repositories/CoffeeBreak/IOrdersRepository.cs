using CoffeeBreak.Domain.Model.DTO.CoffeeBreak;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.Entities.CoffeeBreak;

namespace CoffeeBreak.Domain.Interfaces.Repositories.CoffeeBreak;

/// <summary>O mínimo de um pedido para decidir quem pode agir sobre ele.</summary>
public record OrderInfo(Guid Id, string Number, OrderStatus Status, Guid CreatedById, Guid UnitId, Guid? TeamId, Guid? SupplierId)
{
    /// <summary>O dia do evento chegou: a entrega já pode ser confirmada.</summary>
    public bool EventDayReached { get; init; }
}

public record OrderMail(string Number, string Title, DateOnly? EventDate, TimeOnly? EventStartTime, string? Place,
    int? Participants, decimal Total, string CreatorEmail);

public interface IOrdersRepository
{
    Task<OrderInfo?> GetInfo(Guid id, CancellationToken cancellationToken);
    Task<bool> InScope(ScopeFilter filter, Guid id, CancellationToken cancellationToken);
    Task<ProductImageContent?> ProductImage(Guid productId, CancellationToken cancellationToken);
    /// <summary>Quais dos pedidos informados estão ao alcance.</summary>
    Task<IReadOnlyList<Guid>> IdsInScope(ScopeFilter filter, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
    Task<bool> IsTeamMember(Guid userId, Guid teamId, CancellationToken cancellationToken);
    Task<bool> TeamAllowed(ScopeFilter filter, Guid teamId, CancellationToken cancellationToken);

    Task<PagedResult<OrderShort>> GetAll(ListQuery query, OrderListRequest filters, bool isManager, CancellationToken cancellationToken);
    Task<OrderResponse?> Get(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<OrderHistoryItem>> History(Guid id, CancellationToken cancellationToken);

    Task<Guid> Create(OrderRequest request, Guid userId, CancellationToken cancellationToken);
    Task Update(Guid id, OrderRequest request, Guid userId, CancellationToken cancellationToken);
    Task AddItem(Guid id, OrderItemRequest request, Guid userId, CancellationToken cancellationToken);
    Task ChangeItem(Guid id, Guid itemId, OrderItemChange request, Guid userId, CancellationToken cancellationToken);
    Task RemoveItem(Guid id, Guid itemId, byte[]? version, Guid userId, CancellationToken cancellationToken);

    Task Submit(Guid id, byte[]? version, Guid userId, CancellationToken cancellationToken);
    Task Decide(Guid id, bool approve, string? reason, bool isManager, bool onBehalf, byte[]? version, Guid userId,
        CancellationToken cancellationToken);
    Task Receive(Guid id, string? note, byte[]? version, Guid userId, CancellationToken cancellationToken);
    /// <summary>Cancela os pedidos que não receberam a aprovação CECO a tempo e devolve os ids.</summary>
    Task<IReadOnlyList<Guid>> CancelExpired(string reason, CancellationToken cancellationToken);
    Task Cancel(Guid id, string? reason, byte[]? version, Guid userId, CancellationToken cancellationToken);
    Task<Guid> Clone(Guid id, ScopeFilter placement, CancellationToken cancellationToken);

    /// <summary>E-mails de quem pode decidir o pedido na etapa indicada.</summary>
    Task<IReadOnlyList<string>> ApproverEmails(Guid id, OrderStatus step, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> SupplierEmails(Guid id, CancellationToken cancellationToken);
    Task<OrderMail> GetMail(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<OrderOption>> UnitOptions(ScopeFilter filter, CancellationToken cancellationToken);
    Task<IReadOnlyList<OrderOption>> TeamOptions(ScopeFilter filter, Guid unitId, CancellationToken cancellationToken);
    Task<IReadOnlyList<LocationOption>> LocationOptions(ScopeFilter filter, Guid unitId, CancellationToken cancellationToken);
    Task<IReadOnlyList<OrderOption>> SupplierOptions(ScopeFilter filter, Guid unitId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ProductOption>> ProductOptions(Guid supplierId, string? search, CancellationToken cancellationToken);
}
