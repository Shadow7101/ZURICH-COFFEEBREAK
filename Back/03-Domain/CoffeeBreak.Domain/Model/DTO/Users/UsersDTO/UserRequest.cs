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
    [PasswordPolicy]
    public string? Password { get; set; }
    public bool MustChangePassword { get; set; }
    public bool IsAdmin { get; set; }

    /// <summary>Obrigatória na alteração.</summary>
    public byte[]? Version { get; set; }
}
