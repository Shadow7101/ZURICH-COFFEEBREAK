using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Tests.Unit;

public class OrderRulesTests
{
    [Theory]
    [InlineData(20, 3, 60, true)]
    [InlineData(20, 3, 61, false)]
    [InlineData(10, 3, 30, true)]
    [InlineData(10, 3, 31, false)]
    [InlineData(0, 3, 1, false)]
    [InlineData(10, 0, 1, false)]
    [InlineData(10, 3, 0, false)]
    [InlineData(100_000, 1000, 100_000, true)]
    public void Quantidade_respeita_o_limite_por_participante(int people, int perPerson, int quantity, bool valid)
        => Assert.Equal(valid, OrderRules.IsValidQuantity(people, perPerson, quantity));

    [Theory]
    [InlineData("2027-01-04", "2027-01-08")]
    [InlineData("2027-01-07", "2027-01-13")]
    [InlineData("2027-01-08", "2027-01-14")]
    [InlineData("2027-01-09", "2027-01-14")]
    [InlineData("2027-01-28", "2027-02-03")]
    [InlineData("2026-12-30", "2027-01-05")]
    public void Antecedencia_conta_tres_dias_uteis_completos(string submission, string earliest)
        => Assert.Equal(DateOnly.Parse(earliest), OrderRules.EarliestEventDate(DateOnly.Parse(submission), 3));

    [Fact]
    public void Feriado_nao_conta_como_dia_util()
    {
        // Sexta 01/01/2027 é feriado: os três dias úteis passam a ser 31/12, 04/01 e 05/01.
        var holidays = new HashSet<DateOnly> { new(2027, 1, 1) };
        Assert.Equal(new DateOnly(2027, 1, 6), OrderRules.EarliestEventDate(new DateOnly(2026, 12, 30), 3, holidays));
    }

    [Theory]
    [InlineData("11.222.333/0001-81", true)]
    [InlineData("12.ABC.345/01DE-35", true)]
    [InlineData("12abc34501de35", true)]
    [InlineData("11.222.333/0001-82", false)]
    [InlineData("00000000000000", false)]
    [InlineData("123", false)]
    public void Cnpj_numerico_e_alfanumerico(string cnpj, bool valid)
        => Assert.Equal(valid, OrderRules.IsValidCnpj(cnpj));

    [Fact]
    public void Numero_do_pedido() => Assert.Equal("CB-2027-000042", OrderRules.FormatNumber(2027, 42));
}
