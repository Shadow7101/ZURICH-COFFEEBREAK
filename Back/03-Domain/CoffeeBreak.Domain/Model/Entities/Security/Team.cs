using CoffeeBreak.Domain.Model.Entities.Generic;

namespace CoffeeBreak.Domain.Model.Entities.Security;

public class Team : BaseEntity, IAuditableEntity
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public Guid UnitId { get; set; }

    public Unit? Unit { get; set; } = null;

    public IEnumerable<UserTeam> Users { get; set; } = new List<UserTeam>();
}
