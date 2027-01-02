using CoffeeBreak.Domain.Model.DTO.Common;

namespace CoffeeBreak.Domain.Model.DTO.Security.ModulesDTO;

public class ModuleResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Icon { get; set; }
    public int DisplayOrder { get; set; }
    public List<ItemDTO> Resources { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedByName { get; set; }
    public byte[] Version { get; set; } = [];
    public bool IsActive { get; set; }
}
