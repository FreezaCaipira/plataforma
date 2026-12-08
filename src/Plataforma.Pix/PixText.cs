using System.Globalization;
using System.Text;

namespace Plataforma.Pix;

/// <summary>Limpeza dos textos livres do BR Code (nome do recebedor e cidade).</summary>
internal static class PixText
{
    /// <summary>
    /// Remove acentos, converte para maiúsculas e mantém só ASCII <c>[A-Z0-9 ]</c>. Junta espaços repetidos, faz
    /// trim e só então corta em <paramref name="maxLength"/> (limpar primeiro, cortar depois), sem deixar espaço no fim.
    /// </summary>
    internal static string Sanitize(string? input, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(input.Length);
        var pendingSpace = false;

        foreach (var c in input.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var upper = char.ToUpperInvariant(c);
            if (upper is >= 'A' and <= 'Z' or >= '0' and <= '9')
            {
                if (pendingSpace && builder.Length > 0)
                {
                    builder.Append(' ');
                }

                pendingSpace = false;
                builder.Append(upper);
            }
            else if (char.IsWhiteSpace(c))
            {
                pendingSpace = true;
            }
            // Qualquer outro caractere (&, ponto, hífen, ß, ø...) é descartado sem separar palavras.
        }

        var clean = builder.ToString();
        return clean.Length <= maxLength ? clean : clean[..maxLength].TrimEnd();
    }
}
