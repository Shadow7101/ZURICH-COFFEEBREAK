using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace CoffeeBreak.Domain.Model.More;

/// <summary>
/// CSV para planilhas: UTF-8 com BOM, separado por ponto e vírgula, aspas conforme a RFC 4180. Células que a
/// planilha interpretaria como fórmula ganham um apóstrofo, retirado na leitura.
/// </summary>
public static partial class Csv
{
    public const int MaxBytes = 5 * 1024 * 1024;
    public const int MaxRows = 5000;

    static Csv() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public static byte[] Write(IEnumerable<IEnumerable<string>> rows)
    {
        var text = new StringBuilder();
        foreach (var row in rows)
            text.Append(string.Join(';', row.Select(Cell))).Append("\r\n");
        return [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(text.ToString())];
    }

    /// <summary>As linhas do arquivo, com o cabeçalho. O separador (";" ou ",") sai da primeira linha.</summary>
    public static List<List<string>> Read(byte[] content)
    {
        if (content.Length == 0)
            throw new BusinessException("O arquivo está vazio.");
        if (content.Length > MaxBytes)
            throw new BusinessException("O arquivo deve ter no máximo 5 MB.");

        var text = Decode(content);
        if (text.Contains('\0'))
            throw new BusinessException("O arquivo não é um CSV de texto.");

        var header = text.Split('\n', 2)[0];
        var separator = header.Count(c => c == ';') >= header.Count(c => c == ',') ? ';' : ',';

        var rows = new List<List<string>>();
        var row = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (quoted)
            {
                if (c != '"')
                    cell.Append(c);
                else if (i + 1 < text.Length && text[i + 1] == '"')
                    cell.Append(text[++i]);
                else
                    quoted = false;
            }
            else if (c == '"' && cell.Length == 0)
                quoted = true;
            else if (c == separator)
                EndCell();
            else if (c == '\n' || c == '\r')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                    i++;
                EndRow();
            }
            else
                cell.Append(c);
        }
        if (quoted)
            throw new BusinessException("O arquivo tem aspas sem fechamento.");
        if (cell.Length > 0 || row.Count > 0)
            EndRow();
        return rows;

        void EndCell()
        {
            row.Add(Unescape(cell.ToString()));
            cell.Clear();
        }

        void EndRow()
        {
            EndCell();
            rows.Add(row);
            row = [];
            // Conta o cabeçalho.
            if (rows.Count > MaxRows + 1)
                throw new BusinessException($"O arquivo deve ter no máximo {MaxRows} linhas de produtos.");
        }
    }

    /// <summary>Texto para comparar nomes: sem diferença de maiúsculas nem de espaços repetidos.</summary>
    public static string Key(string value)
        => Spaces().Replace(value.Trim(), " ").ToUpperInvariant();

    /// <summary>Nome de coluna: também sem acentos.</summary>
    public static string HeaderKey(string value)
        => string.Concat(Key(value).Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark));

    // A planilha em português costuma salvar em Windows-1252 quando não se escolhe "CSV UTF-8".
    private static string Decode(byte[] content)
    {
        try
        {
            return new UTF8Encoding(false, true).GetString(content).TrimStart('\uFEFF');
        }
        catch (DecoderFallbackException)
        {
            return Encoding.GetEncoding(1252).GetString(content);
        }
    }

    private static string Cell(string value)
    {
        if (Formula().IsMatch(value))
            value = "'" + value;
        return value.AsSpan().IndexOfAny(";\"\r\n") < 0 ? value : $"\"{value.Replace("\"", "\"\"")}\"";
    }

    private static string Unescape(string value)
        => value.StartsWith('\'') && Formula().IsMatch(value) ? value[1..] : value;

    // Apóstrofos antes do sinal também contam, para a ida e volta não perder nenhum.
    [GeneratedRegex(@"^'*[=+\-@\t\r]")]
    private static partial Regex Formula();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
