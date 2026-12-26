namespace CoffeeBreak.Domain.Model.Entities.Menu;

/// <summary>Abrangência da permissão: None, Own, Team, Unit, Tenant.</summary>
public class Scope
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; } = null;
}
