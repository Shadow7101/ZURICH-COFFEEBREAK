using System.ComponentModel.DataAnnotations;

namespace CoffeeBreak.Domain.Model.DTO.Security.PrivilegesDTO;

public class PrivilegeRequest
{
    [Required]
    public Guid RoleId { get; set; }
    [Required]
    public Guid ResourceId { get; set; }
    [Required]
    public int SecurityActionId { get; set; }
    [Required]
    public int ScopeId { get; set; }

    /// <summary>Obrigatória na alteração.</summary>
    public byte[]? Version { get; set; }
}
