namespace CoffeeBreak.Domain.Model.DTO.Security.UnitsDTO;

public class UnitShort
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
}
