using CoffeeBreak.Domain.Model.Entities.Generic;
using CoffeeBreak.Domain.Model.Entities.Location;
using CoffeeBreak.Domain.Model.Entities.Security;

namespace CoffeeBreak.Domain.Model.Entities.CoffeeBreak;

public class Supplier : BaseEntity, IAuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string LegalName { get; set; } = string.Empty;

    /// <summary>14 caracteres, sem pontuação (aceita o formato alfanumérico).</summary>
    public string Cnpj { get; set; } = string.Empty;

    public string? Phone { get; set; }
    public string Email { get; set; } = string.Empty;
    public string? Description { get; set; }

    public ICollection<Approver> Approvers { get; set; } = [];
    public ICollection<SupplierUnit> Units { get; set; } = [];
    public ICollection<Product> Products { get; set; } = [];
}
