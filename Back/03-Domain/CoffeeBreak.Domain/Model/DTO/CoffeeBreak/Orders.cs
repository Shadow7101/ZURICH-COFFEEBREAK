using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using CoffeeBreak.Domain.Model.DTO.Common;
using CoffeeBreak.Domain.Model.Entities.CoffeeBreak;

namespace CoffeeBreak.Domain.Model.DTO.CoffeeBreak;

public class OrderRequest
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;
    [StringLength(2000)]
    public string? Description { get; set; }
    [Required]
    public Guid? UnitId { get; set; }
    public Guid? TeamId { get; set; }
    public Guid? EventLocationId { get; set; }
    public Guid? SupplierId { get; set; }
    public DateOnly? EventDate { get; set; }
    public TimeOnly? EventStartTime { get; set; }
    [Range(1, 100_000)]
    public int? QuantityOfPerson { get; set; }
    /// <summary>Obrigatória na alteração.</summary>
    public byte[]? Version { get; set; }
}

public class OrderItemRequest
{
    public Guid ProductId { get; set; }
    [Range(1, 100_000)]
    public int Quantity { get; set; }
    public byte[]? Version { get; set; }
}

public class OrderItemChange
{
    [Range(1, 100_000)]
    public int Quantity { get; set; }
    public byte[]? Version { get; set; }
}

public class OrderCommand
{
    public byte[]? Version { get; set; }
}

public class OrderReasonCommand : OrderCommand
{
    [StringLength(255)]
    public string? Reason { get; set; }
}

public class OrderListRequest : PageRequest
{
    public OrderStatus? Status { get; set; }
    public Guid? UnitId { get; set; }
    public Guid? TeamId { get; set; }
    public Guid? SupplierId { get; set; }
    public DateOnly? EventFrom { get; set; }
    public DateOnly? EventTo { get; set; }
    public bool PendingMyApproval { get; set; }
}

public class OrderShort
{
    public Guid Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public OrderStatus Status { get; set; }
    public DateOnly? EventDate { get; set; }
    public TimeOnly? EventStartTime { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public string? TeamName { get; set; }
    public string? SupplierName { get; set; }
    public int ItemCount { get; set; }
    public decimal TotalAmount { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    /// <summary>A criação, no rascunho; depois, o envio. O cancelado sem envio mantém a criação.</summary>
    public DateTime RequestedAt { get; set; }
    /// <summary>Exigida pelas ações feitas direto na listagem.</summary>
    public byte[] Version { get; set; } = [];
    [JsonIgnore]
    public Guid CreatedById { get; set; }
    /// <summary>Só <c>edit</c>, <c>submit</c> e <c>cancel</c>: o restante é decidido dentro do pedido.</summary>
    public List<string> AllowedActions { get; set; } = [];
}

public class OrderItemResponse
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public UnitOfMeasure UnitOfMeasure { get; set; }
    public int Quantity { get; set; }
    /// <summary>Nulo enquanto os participantes não forem informados.</summary>
    public long? MaximumQuantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalPrice { get; set; }
    public string? Issue { get; set; }
}

public class OrderResponse : AuditedResponse
{
    public Guid Id { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public OrderStatus Status { get; set; }
    public Guid UnitId { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public Guid? TeamId { get; set; }
    public string? TeamName { get; set; }
    public Guid? EventLocationId { get; set; }
    public string? EventLocationName { get; set; }
    public string? EventAddress { get; set; }
    public int? MaxPeople { get; set; }
    public Guid? SupplierId { get; set; }
    public string? SupplierName { get; set; }
    public DateOnly? EventDate { get; set; }
    public TimeOnly? EventStartTime { get; set; }
    public int? QuantityOfPerson { get; set; }
    public decimal TotalAmount { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public string? CancellationReason { get; set; }
    public Guid? ClonedFromOrderId { get; set; }
    public List<OrderItemResponse> Items { get; set; } = [];
    /// <summary>O que impede a submissão (rascunho) ou a aprovação (pendente).</summary>
    public List<string> Issues { get; set; } = [];
    /// <summary>Só para a tela mostrar botões: quem autoriza é a API.</summary>
    public List<string> AllowedActions { get; set; } = [];
}

public class OrderHistoryItem
{
    public ApprovalAction Action { get; set; }
    public OrderStatus FromStatus { get; set; }
    public OrderStatus ToStatus { get; set; }
    public string ActorName { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public bool OnBehalfOfSupplier { get; set; }
    public DateTime OccurredAt { get; set; }
}

public class OrderOption
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public class LocationOption : OrderOption
{
    public string Address { get; set; } = string.Empty;
    public int MaxPeople { get; set; }
}

public class ProductImageContent
{
    public byte[] Content { get; set; } = [];
    public string ContentType { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
}

public class ProductOption : OrderOption
{
    /// <summary>Nulo sem imagem; muda a cada troca.</summary>
    public DateTime? ImageVersion { get; set; }
    public decimal UnitPrice { get; set; }
    public int QuantityPerPerson { get; set; }
    public UnitOfMeasure UnitOfMeasure { get; set; }
}
