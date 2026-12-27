using CoffeeBreak.Domain.Model.Entities.Generic;
using CoffeeBreak.Domain.Model.Entities.Location;
using CoffeeBreak.Domain.Model.Entities.Security;

namespace CoffeeBreak.Domain.Model.Entities.CoffeeBreak;

/// <summary>Unidade atendida por um fornecedor.</summary>
public class SupplierUnit
{
    public Guid SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public Guid UnitId { get; set; }
    public Unit? Unit { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid CreatedById { get; set; }
    public User? CreatedBy { get; set; }
}
