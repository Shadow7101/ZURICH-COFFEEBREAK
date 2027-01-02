using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Domain.Model.DTO.Security.ResourcesDTO;

public class ResourceShort
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public Guid ModuleId { get; set; }
    public Guid? ParentId { get; set; }
    public string? Icon { get; set; }
    public bool IsSystem => SystemCatalog.IsSystemResource(Id);
    public string ModuleName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
