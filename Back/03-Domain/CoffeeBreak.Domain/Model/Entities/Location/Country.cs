namespace CoffeeBreak.Domain.Model.Entities.Location;

/// <summary>País. Catálogo fixo, carregado pelo seed.</summary>
public class Country
{
    /// <summary>Código numérico ISO 3166-1.</summary>
    public int Id { get; set; }
    /// <summary>Desabilitado deixa de ser oferecido em novas seleções.</summary>
    public bool IsActive { get; set; } = true;
    public string Name { get; set; } = string.Empty;
    /// <summary>Sigla ISO de 2 letras.</summary>
    public string Code { get; set; } = string.Empty;
}
