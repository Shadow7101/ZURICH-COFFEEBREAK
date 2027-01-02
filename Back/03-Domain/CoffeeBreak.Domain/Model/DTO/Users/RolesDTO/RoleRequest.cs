using System.ComponentModel.DataAnnotations;


namespace CoffeeBreak.Domain.Model.DTO.Users.RolesDTO;

public class RoleRequest
{
    [Required]
    [StringLength(80, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [StringLength(255)]
    public string? Description { get; set; }

    [Required]
    public bool IsSystem { get; set; }

    /// <summary>Tags do perfil. Sem o campo, as atuais são mantidas; lista vazia retira todas.</summary>
    [MaxLength(20)]
    public List<Guid>? RoleTagIds { get; set; }

    /// <summary>Obrigatória na alteração.</summary>
    public byte[]? Version { get; set; }
    /// <summary>Ausente mantém a situação atual.</summary>
    public bool? IsActive { get; set; }
}
