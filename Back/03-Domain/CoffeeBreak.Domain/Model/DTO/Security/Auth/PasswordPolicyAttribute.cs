using System.ComponentModel.DataAnnotations;

namespace CoffeeBreak.Domain.Model.DTO.Security.Auth;

/// <summary>Senha: 8 a 128 caracteres, com maiúscula, minúscula, número e caractere especial.</summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed class PasswordPolicyAttribute : ValidationAttribute
{
    public const int MinLength = 8;
    public const int MaxLength = 128;

    public PasswordPolicyAttribute()
        : base($"A senha deve ter entre {MinLength} e {MaxLength} caracteres e conter letra maiúscula, letra minúscula, número e caractere especial.") { }

    public override bool IsValid(object? value)
    {
        if (value is null or "")
            return true; // obrigatoriedade é do [Required]
        return value is string p
            && p.Length is >= MinLength and <= MaxLength
            && p.Any(char.IsUpper) && p.Any(char.IsLower) && p.Any(char.IsDigit)
            && p.Any(c => !char.IsLetterOrDigit(c));
    }
}
