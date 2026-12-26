using System.ComponentModel.DataAnnotations;

namespace CoffeeBreak.Domain.Model.DTO.Security.Auth;

public class LoginRequest
{
    [Required, EmailAddress, StringLength(120)]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(PasswordPolicyAttribute.MaxLength)]
    public string Password { get; set; } = string.Empty;
}

public class RefreshTokenRequest
{
    [Required, StringLength(200)]
    public string RefreshToken { get; set; } = string.Empty;
}

public class ForgotPasswordRequest
{
    [Required, EmailAddress, StringLength(120)]
    public string Email { get; set; } = string.Empty;
}

public class ResetPasswordRequest
{
    [Required, EmailAddress, StringLength(120)]
    public string Email { get; set; } = string.Empty;

    [Required, RegularExpression("^[0-9]{6}$", ErrorMessage = "O código deve ter 6 dígitos.")]
    public string Code { get; set; } = string.Empty;

    [Required, PasswordPolicy]
    public string NewPassword { get; set; } = string.Empty;
}

public class ChangePasswordRequest
{
    [Required, StringLength(PasswordPolicyAttribute.MaxLength)]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required, PasswordPolicy]
    public string NewPassword { get; set; } = string.Empty;
}
