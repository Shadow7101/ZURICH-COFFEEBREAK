namespace CoffeeBreak.Domain.Model.Entities.Location;

/// <summary>Estado. Catálogo fixo, carregado pelo seed.</summary>
public class State
{
    /// <summary>Para o Brasil, o código do IBGE.</summary>
    public int Id { get; set; }
    /// <summary>Desabilitado deixa de ser oferecido em novas seleções.</summary>
    public bool IsActive { get; set; } = true;
    public string Name { get; set; } = string.Empty;
    /// <summary>Sigla (UF).</summary>
    public string Code { get; set; } = string.Empty;
    public int CountryId { get; set; }
    public Country? Country { get; set; }
}
