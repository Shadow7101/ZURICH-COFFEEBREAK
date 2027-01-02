namespace CoffeeBreak.Domain.Model.DTO.Security.UnitsDTO;

public class UnitShort
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public string? City { get; set; }
    public string? StateCode { get; set; }
    public string? ManagerName { get; set; }
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
