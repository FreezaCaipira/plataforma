namespace Plataforma.Pix;

/// <summary>
/// Confere se os bytes de um arquivo batem com o tipo de imagem declarado, pela assinatura
/// (magic bytes). O MIME enviado pelo navegador é controlado pelo cliente e não basta sozinho.
/// </summary>
public static class ImageSignatureValidator
{
    /// <summary>
    /// Indica se o início de <paramref name="bytes"/> corresponde a <paramref name="mimeType"/>.
    /// Tipos aceitos: <c>image/jpeg</c>, <c>image/png</c> e <c>image/webp</c> (sem diferenciar maiúsculas).
    /// </summary>
    /// <param name="bytes">Início do arquivo. Para WebP bastam os 12 primeiros bytes.</param>
    /// <param name="mimeType">Tipo MIME declarado.</param>
    /// <returns><c>true</c> se a assinatura corresponde. Tipo desconhecido ou nulo retorna <c>false</c>.</returns>
    public static bool MatchesDeclaredType(ReadOnlySpan<byte> bytes, string? mimeType)
    {
        if (bytes.Length < 4 || mimeType is null)
        {
            return false;
        }

        return mimeType.ToLowerInvariant() switch
        {
            // JPEG: FF D8 FF
            "image/jpeg" => bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
            // PNG: 89 50 4E 47 (os outros 4 bytes da assinatura são sempre 0D 0A 1A 0A)
            "image/png" => bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47,
            // WebP: "RIFF" <tamanho de 4 bytes> "WEBP"
            "image/webp" => bytes.Length >= 12
                && bytes[..4].SequenceEqual("RIFF"u8)
                && bytes[8..12].SequenceEqual("WEBP"u8),
            _ => false,
        };
    }
}
