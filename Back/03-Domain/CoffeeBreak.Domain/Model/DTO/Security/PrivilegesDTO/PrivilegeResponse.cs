namespace CoffeeBreak.Domain.Model.DTO.Security.PrivilegesDTO;

public class PrivilegeResponse
{
    public Guid Id { get; set; }
    public Guid RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public Guid ResourceId { get; set; }
    public string ResourceName { get; set; } = string.Empty;
    public int SecurityActionId { get; set; }
    public string SecurityActionName { get; set; } = string.Empty;
    public int ScopeId { get; set; }
    public string ScopeName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedByName { get; set; }
    public byte[] Version { get; set; } = [];
}
