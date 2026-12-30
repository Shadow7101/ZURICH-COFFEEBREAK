using System.ComponentModel.DataAnnotations;

namespace CoffeeBreak.Domain.Model.DTO.Users.RoleTagsDTO;

public class RoleTagRequest
{
    [Required]
    [StringLength(30, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^(primary|secondary|success|warning|error|info)$", ErrorMessage = "Cor inválida.")]
    public string Color { get; set; } = "primary";

    /// <summary>Obrigatória na alteração.</summary>
    public byte[]? Version { get; set; }
}
