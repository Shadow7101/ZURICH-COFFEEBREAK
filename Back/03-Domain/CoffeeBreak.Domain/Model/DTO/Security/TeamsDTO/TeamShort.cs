namespace CoffeeBreak.Domain.Model.DTO.Security.TeamsDTO;

public class TeamShort
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string UnitName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string CreatedByName { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
