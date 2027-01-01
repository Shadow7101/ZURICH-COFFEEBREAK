using System.Text;
using CoffeeBreak.Domain.Model.More;

namespace CoffeeBreak.Tests.Unit;

public class CsvTests
{
    [Theory]
    [InlineData("=1+1")]
    [InlineData("+55 11")]
    [InlineData("-10")]
    [InlineData("@soma")]
    [InlineData("'=já tinha apóstrofo")]
    [InlineData("texto; com \"aspas\"\ne duas linhas")]
    [InlineData("'aspas simples")]
    public void Ida_e_volta_nao_perde_nada(string value)
        => Assert.Equal(value, Csv.Read(Csv.Write([[value, "fim"]]))[0][0]);

    [Fact]
    public void Formulas_saem_neutralizadas()
        => Assert.Contains("'=HYPERLINK", Encoding.UTF8.GetString(Csv.Write([["=HYPERLINK(1)"]])));

    [Fact]
    public void Aceita_virgula_como_separador_e_Windows_1252()
    {
        var rows = Csv.Read([.. "Nome,Pre"u8, 0xE7, .. "o\r\nP"u8, 0xE3, .. "o,2\r\n"u8]);

        Assert.Equal(["Nome", "Preço"], rows[0]);
        Assert.Equal(["Pão", "2"], rows[1]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Nome\n\"sem fim")]
    [InlineData("a\0b")]
    public void Arquivo_quebrado_e_recusado(string content)
        => Assert.Throws<BusinessException>(() => Csv.Read(Encoding.UTF8.GetBytes(content)));

    [Fact]
    public void Limita_as_linhas()
        => Assert.Throws<BusinessException>(() => Csv.Read(Encoding.UTF8.GetBytes(new string('\n', Csv.MaxRows + 2))));

    [Theory]
    [InlineData("4,50", "4.50")]
    [InlineData("4.50", "4.50")]
    [InlineData("1.234,50", "1234.50")]
    [InlineData("R$ 1.234", "1234")]
    [InlineData("0", "0")]
    public void Preco_aceita_os_formatos_da_planilha(string text, string expected)
    {
        Assert.True(ProductSheet.TryPrice(text, out var price));
        Assert.Equal(decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), price);
    }

    [Theory]
    [InlineData("")]
    [InlineData("-1")]
    [InlineData("1,234")]
    [InlineData("10000000")]
    [InlineData("1e3")]
    public void Preco_invalido(string text) => Assert.False(ProductSheet.TryPrice(text, out _));
}
