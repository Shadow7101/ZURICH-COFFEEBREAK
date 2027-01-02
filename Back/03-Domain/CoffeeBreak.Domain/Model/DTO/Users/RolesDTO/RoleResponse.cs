
using CoffeeBreak.Domain.Model.DTO.Users.RoleTagsDTO;

namespace CoffeeBreak.Domain.Model.DTO.Users.RolesDTO;

public class RoleResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsSystem { get; set; }
    public List<RoleTagShort> Tags { get; set; } = [];
    public List<RolePrivilegeDTO> Privileges { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedByName { get; set; }
    public byte[] Version { get; set; } = [];
    public bool IsActive { get; set; }
}
