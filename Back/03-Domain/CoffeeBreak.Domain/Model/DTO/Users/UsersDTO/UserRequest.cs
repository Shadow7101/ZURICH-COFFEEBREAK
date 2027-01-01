using System.ComponentModel.DataAnnotations;
using CoffeeBreak.Domain.Model.DTO.Security.Auth;

namespace CoffeeBreak.Domain.Model.DTO.Users.UsersDTO;

public class UserRequest
{
    [Required, MaxLength(80)]
    public string FirstName { get; set; } = string.Empty;
    [Required, MaxLength(80)]
    public string LastName { get; set; } = string.Empty;
    [Required, EmailAddress, MaxLength(120)]
    public string Email { get; set; } = string.Empty;
    [Required, MaxLength(80)]
    public string Position { get; set; } = string.Empty;
    /// <summary>Opcional. De 8 a 15 dígitos (código do país, DDD e número), com a pontuação usual.</summary>
    [MaxLength(20), RegularExpression(@"^(?=(\D*\d){8,15}\D*$)[\d\s()+-]+$", ErrorMessage = "Informe o celular com DDD.")]
    public string? MobilePhone { get; set; }
    [BirthDate]
    public DateOnly? BirthDate { get; set; }
    [Cpf]
    public string? Cpf { get; set; }
    [PasswordPolicy]
    public string? Password { get; set; }
    public bool MustChangePassword { get; set; }
    public bool IsAdmin { get; set; }

    /// <summary>Obrigatória na alteração.</summary>
    public byte[]? Version { get; set; }
}
