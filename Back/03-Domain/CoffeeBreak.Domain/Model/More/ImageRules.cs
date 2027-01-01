namespace CoffeeBreak.Domain.Model.More;

/// <summary>Imagens aceitas: reconhecidas pelo conteúdo, nunca pelo nome ou pelo tipo que o cliente informa.</summary>
public static class ImageRules
{
    public const int MaxBytes = 2 * 1024 * 1024;

    /// <summary>Nulo quando não é JPEG, PNG ou WebP. SVG fica de fora, porque pode conter script.</summary>
    public static string? ContentType(ReadOnlySpan<byte> content)
    {
        if (content.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
            return "image/jpeg";
        if (content.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
            return "image/png";
        if (content.Length >= 12 && content.StartsWith("RIFF"u8) && content[8..12].SequenceEqual("WEBP"u8))
            return "image/webp";
        return null;
    }
}
