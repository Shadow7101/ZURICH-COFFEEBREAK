using CoffeeBreak.Domain.Model.Entities.Generic;
using CoffeeBreak.Domain.Model.Entities.Location;
using CoffeeBreak.Domain.Model.Entities.Security;

namespace CoffeeBreak.Domain.Model.Entities.CoffeeBreak;

public enum UnitOfMeasure { Unit = 1, Package = 2, Tray = 3, Liter = 4 }

public class Product : BaseEntity, IAuditableEntity
{
    public Guid SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public Guid BrandId { get; set; }
    public Brand? Brand { get; set; }
    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal UnitPrice { get; set; }

    /// <summary>Máximo de unidades por participante. Só Facilities altera.</summary>
    public int QuantityPerPerson { get; set; } = 1;

    public UnitOfMeasure UnitOfMeasure { get; set; } = UnitOfMeasure.Unit;

    public ProductImage? Image { get; set; }
}
