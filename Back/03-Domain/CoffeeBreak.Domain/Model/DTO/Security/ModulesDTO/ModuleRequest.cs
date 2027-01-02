using System.ComponentModel.DataAnnotations;

namespace CoffeeBreak.Domain.Model.DTO.Security.ModulesDTO;

public class ModuleRequest
{
    [Required, StringLength(80, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
    [StringLength(255)]
    public string? Description { get; set; }
    [StringLength(50)]
    public string? Icon { get; set; }
    public int DisplayOrder { get; set; }

    /// <summary>Obrigatória na alteração.</summary>
    public byte[]? Version { get; set; }
    /// <summary>Ausente mantém a situação atual.</summary>
    public bool? IsActive { get; set; }
}
