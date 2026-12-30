using CoffeeBreak.Domain.Model.Entities.Generic;
using CoffeeBreak.Domain.Model.Entities.Menu;

namespace CoffeeBreak.Domain.Model.Entities.Security;

public class Role : BaseEntity, IAuditableEntity
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsSystem { get; set; }

    public ICollection<User> Users { get; set; } = [];

    public ICollection<Privilege> Privileges { get; set; } = [];

    public ICollection<RoleRoleTags> RoleTags { get; set; } = [];

    public bool IsAdministrator => IsSystem && Name == global::CoffeeBreak.Domain.Model.Seed.Security.Roles[0].Name;
}
