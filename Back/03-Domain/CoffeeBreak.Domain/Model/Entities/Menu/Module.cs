using CoffeeBreak.Domain.Model.Entities.Generic;

namespace CoffeeBreak.Domain.Model.Entities.Menu;

/// <summary>Agrupador do menu.</summary>
public class Module : BaseEntity, IAuditableEntity 
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; } = null;
    public string? Icon { get; set; } = null;
    public int DisplayOrder { get; set; }

    public ICollection<Resource> Resources { get; set; } = [];
}
