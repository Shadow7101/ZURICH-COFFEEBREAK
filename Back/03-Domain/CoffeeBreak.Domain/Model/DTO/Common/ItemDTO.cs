namespace CoffeeBreak.Domain.Model.DTO.Common;

/// <summary>Referência resumida a uma entidade relacionada.</summary>
public class ItemDTO
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
