using CoffeeBreak.Domain.Model.Entities.Generic;
using CoffeeBreak.Domain.Model.Entities.Location;
using CoffeeBreak.Domain.Model.Entities.Security;

namespace CoffeeBreak.Domain.Model.Entities.CoffeeBreak;

public enum ApprovalAction { Submit = 1, ApproveCeco = 2, ApproveSupplier = 3, Reject = 4, Cancel = 5, Receive = 6 }

/// <summary>Decisão registrada. Só recebe inclusões.</summary>
public class OrderApprovalHistory
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public Order? Order { get; set; }
    public ApprovalAction Action { get; set; }
    public OrderStatus FromStatus { get; set; }
    public OrderStatus ToStatus { get; set; }
    /// <summary>Nulo quando o sistema agiu sozinho.</summary>
    public Guid? ActorUserId { get; set; }
    public User? ActorUser { get; set; }
    public string? Reason { get; set; }
    /// <summary>Administrador ou Facilities decidiu a etapa do fornecedor no lugar dele.</summary>
    public bool OnBehalfOfSupplier { get; set; }
    public DateTime OccurredAt { get; set; }
}
