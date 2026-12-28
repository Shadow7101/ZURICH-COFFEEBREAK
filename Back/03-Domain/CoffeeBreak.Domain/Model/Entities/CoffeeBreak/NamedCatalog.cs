using CoffeeBreak.Domain.Model.Entities.Generic;

namespace CoffeeBreak.Domain.Model.Entities.CoffeeBreak;

/// <summary>Cadastro de nome e descrição. Não é mapeado como entidade própria.</summary>
public abstract class NamedCatalog : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}
