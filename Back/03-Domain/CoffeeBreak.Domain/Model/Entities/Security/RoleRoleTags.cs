namespace CoffeeBreak.Domain.Model.Entities.Security;

public class RoleRoleTags
{
    public Guid RoleId { get; set; }
    public Role? Role { get; set; } = null;
    public Guid RoleTagId { get; set; }
    public RoleTags? RoleTags { get; set; } = null;
}
