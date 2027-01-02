using System.ComponentModel.DataAnnotations;

namespace CoffeeBreak.Domain.Model.DTO.Location;

public class CountryRequest
{
    /// <summary>Código numérico ISO 3166-1. Informado no cadastro e não muda depois.</summary>
    public int Id { get; set; }
    [Required, StringLength(80, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
    [Required, RegularExpression("^[A-Za-z]{2}$", ErrorMessage = "Informe a sigla com 2 letras.")]
    public string Code { get; set; } = string.Empty;
    /// <summary>Ausente mantém a situação atual.</summary>
    public bool? IsActive { get; set; }
}

public class CountryResponse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public class CountryShort : CountryResponse;
