using System.ComponentModel.DataAnnotations;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Domain.Model.DTO.Security.Auth;

/// <summary>CPF com ou sem pontuação. Vazio é aceito: a obrigatoriedade é do [Required].</summary>
public sealed class CpfAttribute : ValidationAttribute
{
    public CpfAttribute() : base("Informe um CPF válido.") { }

    public override bool IsValid(object? value)
        => value is null || value is string cpf && (string.IsNullOrWhiteSpace(cpf)
            || cpf.All(c => char.IsAsciiDigit(c) || c is '.' or '-' or ' ') && PersonRules.IsValidCpf(cpf));
}

public sealed class BirthDateAttribute : ValidationAttribute
{
    public BirthDateAttribute() : base("Informe uma data de nascimento válida.") { }

    public override bool IsValid(object? value)
        => value is null || value is DateOnly date
            && date >= PersonRules.MinimumBirthDate && date <= DateOnly.FromDateTime(DateTime.UtcNow);
}
