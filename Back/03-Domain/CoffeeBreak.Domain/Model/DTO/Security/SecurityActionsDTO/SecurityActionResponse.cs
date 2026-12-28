namespace CoffeeBreak.Domain.Model.DTO.Security.SecurityActionsDTO;

public class SecurityActionResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}
