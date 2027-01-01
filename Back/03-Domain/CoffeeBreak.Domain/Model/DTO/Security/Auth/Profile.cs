using System.ComponentModel.DataAnnotations;

namespace CoffeeBreak.Domain.Model.DTO.Security.Auth;

/// <summary>
/// O que o usuário altera nos próprios dados. Os limites acompanham os de UserRequest; e-mail, senha e perfis ficam
/// de fora de propósito.
/// </summary>
public class ProfileRequest
{
    [Required, MaxLength(80)]
    public string FirstName { get; set; } = string.Empty;
    [Required, MaxLength(80)]
    public string LastName { get; set; } = string.Empty;
    [Required, MaxLength(80)]
    public string Position { get; set; } = string.Empty;
    /// <summary>Opcional. De 8 a 15 dígitos (código do país, DDD e número), com a pontuação usual.</summary>
    [MaxLength(20), RegularExpression(@"^(?=(\D*\d){8,15}\D*$)[\d\s()+-]+$", ErrorMessage = "Informe o celular com DDD.")]
    public string? MobilePhone { get; set; }
    [BirthDate]
    public DateOnly? BirthDate { get; set; }
    [Cpf]
    public string? Cpf { get; set; }
    /// <summary>Versão lida: obrigatória.</summary>
    public byte[]? Version { get; set; }
}

public class ProfileResponse
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Position { get; set; } = string.Empty;
    public string? MobilePhone { get; set; }
    public DateOnly? BirthDate { get; set; }
    public string? Cpf { get; set; }
    public byte[] Version { get; set; } = [];
}
