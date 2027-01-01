namespace CoffeeBreak.Domain.Model.More;

/// <summary>Regras dos dados pessoais do usuário. O frontend repete as mesmas no cpf-field.</summary>
public static class PersonRules
{
    public static readonly DateOnly MinimumBirthDate = new(1900, 1, 1);

    /// <summary>Só os dígitos, como o CPF é gravado; nulo quando não informado.</summary>
    public static string? Digits(string? cpf)
        => string.IsNullOrWhiteSpace(cpf) ? null : new string(cpf.Where(char.IsAsciiDigit).ToArray());

    /// <summary>11 dígitos, não todos iguais, com os dois verificadores corretos.</summary>
    public static bool IsValidCpf(string? cpf)
    {
        var digits = Digits(cpf);
        if (digits is not { Length: 11 } || digits.Distinct().Count() == 1)
            return false;
        return CheckDigit(digits, 9) == digits[9] - '0' && CheckDigit(digits, 10) == digits[10] - '0';
    }

    private static int CheckDigit(string digits, int length)
    {
        var sum = 0;
        for (var i = 0; i < length; i++)
            sum += (digits[i] - '0') * (length + 1 - i);
        var rest = sum * 10 % 11;
        return rest == 10 ? 0 : rest;
    }
}
