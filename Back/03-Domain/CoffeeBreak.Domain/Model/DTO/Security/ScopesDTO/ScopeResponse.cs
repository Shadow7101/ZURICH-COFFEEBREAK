namespace CoffeeBreak.Domain.Model.DTO.Security.ScopesDTO;

public class ScopeResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}
