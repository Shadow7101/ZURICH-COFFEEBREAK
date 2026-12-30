using System.Text.RegularExpressions;

namespace CoffeeBreak.Domain.Model.More;

/// <summary>Parâmetros do módulo Coffee Break.</summary>
public class CoffeeBreakSettings
{
    public const string SectionName = "CoffeeBreak";

    /// <summary>Endereço do sistema, usado nos links dos e-mails.</summary>
    public string AppUrl { get; set; } = "https://localhost:4200";

    public int MinimumBusinessDays { get; set; } = 3;

    public string TimeZone { get; set; } = "America/Sao_Paulo";
}

/// <summary>Cálculos do módulo, sem dependência de banco.</summary>
public static partial class OrderRules
{
    /// <summary>Sem a aprovação CECO até este prazo antes do evento, o pedido é cancelado.</summary>
    public static readonly TimeSpan CecoDeadline = TimeSpan.FromHours(24);

    public static bool IsValidQuantity(int quantityOfPerson, int quantityPerPerson, int requestedQuantity)
    {
        if (quantityOfPerson <= 0 || quantityPerPerson <= 0 || requestedQuantity <= 0)
            return false;

        return requestedQuantity <= (long)quantityOfPerson * quantityPerPerson;
    }

    /// <summary>
    /// Primeira data de evento aceita: entre a submissão e o evento precisa haver a quantidade pedida de dias úteis
    /// (segunda a sexta, fora os feriados), sem contar os dois extremos.
    /// </summary>
    public static DateOnly EarliestEventDate(DateOnly submission, int businessDays, IReadOnlySet<DateOnly>? holidays = null)
    {
        var date = submission;
        var counted = 0;
        while (counted < businessDays)
        {
            date = date.AddDays(1);
            if (date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && holidays?.Contains(date) != true)
                counted++;
        }
        return date.AddDays(1);
    }

    public static string FormatNumber(int year, int sequence) => $"CB-{year:0000}-{sequence:000000}";

    public static string NormalizeCnpj(string value)
        => new string(value.Where(c => c is not ('.' or '/' or '-' or ' ')).ToArray()).ToUpperInvariant();

    /// <summary>CNPJ numérico ou alfanumérico: módulo 11, com o valor do caractere igual ao ASCII menos 48.</summary>
    public static bool IsValidCnpj(string value)
    {
        var cnpj = NormalizeCnpj(value);
        if (!CnpjFormat().IsMatch(cnpj) || cnpj.Distinct().Count() == 1)
            return false;

        return cnpj[12] - '0' == Digit(cnpj, 12) && cnpj[13] - '0' == Digit(cnpj, 13);

        static int Digit(string cnpj, int length)
        {
            var sum = 0;
            var weight = 2;
            for (var i = length - 1; i >= 0; i--)
            {
                sum += (cnpj[i] - '0') * weight;
                weight = weight == 9 ? 2 : weight + 1;
            }
            var remainder = sum % 11;
            return remainder < 2 ? 0 : 11 - remainder;
        }
    }

    [GeneratedRegex("^[0-9A-Z]{12}[0-9]{2}$")]
    private static partial Regex CnpjFormat();
}
