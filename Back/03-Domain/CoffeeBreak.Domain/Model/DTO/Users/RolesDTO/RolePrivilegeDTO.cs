namespace CoffeeBreak.Domain.Model.DTO.Users.RolesDTO;

/// <summary>Uma permissão do perfil: o que se pode fazer em um recurso e até onde.</summary>
public class RolePrivilegeDTO
{
    public Guid Id { get; set; }
    public Guid ResourceId { get; set; }
    public int SecurityActionId { get; set; }
    public int ScopeId { get; set; }
    /// <summary>Exigida para alterar o escopo.</summary>
    public byte[] Version { get; set; } = [];
}
