using System.ComponentModel.DataAnnotations;

namespace CoffeeBreak.Domain.Model.DTO.Security.UnitsDTO;

public class UnitRequest
{
    [Required, StringLength(80, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
    [StringLength(255)]
    public string? Description { get; set; }

    [StringLength(20)]
    public string? Code { get; set; }
    [StringLength(80)]
    public string? City { get; set; }
    [RegularExpression("^[A-Za-z]{2}$", ErrorMessage = "Informe a sigla do estado com 2 letras.")]
    public string? State { get; set; }
    public Guid? ManagerId { get; set; }

    /// <summary>Obrigatória na alteração.</summary>
    public byte[]? Version { get; set; }
}
