using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Domain.Model.DTO.Security.ResourcesDTO;

public class ResourceResponse
{
    public Guid Id { get; set; }
    public bool IsSystem => SystemCatalog.IsSystemResource(Id);
    public Guid ModuleId { get; set; }
    public string ModuleName { get; set; } = string.Empty;
    public Guid? ParentId { get; set; }
    public string? ParentName { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsMenu { get; set; }
    public bool IsFeatureEnabled { get; set; }
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedByName { get; set; }
    public byte[] Version { get; set; } = [];
    public bool IsActive { get; set; }
}
