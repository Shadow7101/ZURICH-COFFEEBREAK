using CoffeeBreak.Domain.Model.Entities.Generic;

namespace CoffeeBreak.Domain.Model.Entities.Security;

public class Unit : BaseEntity, IAuditableEntity
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public IEnumerable<UserUnit> Users { get; set; } = new List<UserUnit>();
}
