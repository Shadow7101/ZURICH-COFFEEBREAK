using CoffeeBreak.Domain.Model.DTO.Common;

namespace CoffeeBreak.Domain.Model.DTO.Security.UnitsDTO;

public class UnitResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Code { get; set; }
    public string? City { get; set; }
    public string? State { get; set; }
    public Guid? ManagerId { get; set; }
    public string? ManagerName { get; set; }
    public List<ItemDTO> Teams { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedByName { get; set; }
    public byte[] Version { get; set; } = [];
}
