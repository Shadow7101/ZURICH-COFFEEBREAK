namespace CoffeeBreak.Domain.Model.DTO.Security.PrivilegesDTO;

public class PrivilegeShort
{
    public Guid Id { get; set; }
    public Guid RoleId { get; set; }
    public int SecurityActionId { get; set; }
    public int ScopeId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public string ResourceName { get; set; } = string.Empty;
    public string SecurityActionName { get; set; } = string.Empty;
    public string ScopeName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
}
