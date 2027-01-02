using System.ComponentModel.DataAnnotations;

namespace CoffeeBreak.Domain.Model.DTO.Security.ResourcesDTO;

public class ResourceRequest
{
    [Required]
    public Guid ModuleId { get; set; }
    public Guid? ParentId { get; set; }
    [Required, StringLength(256)]
    public string Name { get; set; } = string.Empty;
    [Required, StringLength(256)]
    public string Url { get; set; } = string.Empty;
    [StringLength(256)]
    public string? Icon { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsMenu { get; set; }
    public bool IsFeatureEnabled { get; set; }

    /// <summary>Obrigatória na alteração.</summary>
    public byte[]? Version { get; set; }
    /// <summary>Ausente mantém a situação atual.</summary>
    public bool? IsActive { get; set; }
}
