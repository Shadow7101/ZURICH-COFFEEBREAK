using CoffeeBreak.Domain.Model.DTO.Users.RoleTagsDTO;

namespace CoffeeBreak.Domain.Model.DTO.Users.RolesDTO;

public class RoleShort
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<RoleTagShort> Tags { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public bool IsSystem { get; set; }
}
