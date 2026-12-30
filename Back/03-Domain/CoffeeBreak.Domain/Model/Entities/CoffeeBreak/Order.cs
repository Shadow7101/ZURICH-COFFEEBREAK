using CoffeeBreak.Domain.Model.Entities.Generic;
using CoffeeBreak.Domain.Model.Entities.Location;
using CoffeeBreak.Domain.Model.Entities.Security;

namespace CoffeeBreak.Domain.Model.Entities.CoffeeBreak;

public enum OrderStatus
{
    Draft = 1,
    PendingCECOApproval = 2,
    PendingSupplierApproval = 3,
    Approved = 5,
    Rejected = 6,
    /// <summary>A entrega foi confirmada.</summary>
    Received = 7,
    Cancelled = 9
}

/// <summary>Pedido de coffee break para um evento. Nunca é excluído: é cancelado.</summary>
public class Order : BaseEntity, IAuditableEntity
{
    public string Number { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Draft;
    public Guid UnitId { get; set; }
    public Unit? Unit { get; set; }
    public Guid? TeamId { get; set; }
    public Team? Team { get; set; }
    public Guid? EventLocationId { get; set; }
    public EventLocation? EventLocation { get; set; }
    public Guid? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public DateOnly? EventDate { get; set; }
    public TimeOnly? EventStartTime { get; set; }
    public int? QuantityOfPerson { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime? CancelledAt { get; set; }
    public Guid? CancelledById { get; set; }
    public User? CancelledBy { get; set; }
    public Guid? ClonedFromOrderId { get; set; }
    public Order? ClonedFromOrder { get; set; }
    public ICollection<OrderItem> Items { get; set; } = [];
    public ICollection<OrderApprovalHistory> History { get; set; } = [];
}
