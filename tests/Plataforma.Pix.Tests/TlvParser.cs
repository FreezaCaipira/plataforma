using System.Globalization;
using System.Text;

namespace Plataforma.Pix.Tests;

/// <summary>
/// Parser TLV independente do código de produção, só para os testes. Interpreta o payload byte a byte (UTF-8),
/// como um leitor de QR faria, e recalcula o CRC16 com uma implementação própria.
/// </summary>
internal static class TlvParser
{
    public static List<KeyValuePair<string, string>> Parse(string payload)
    {
        var bytes = Encoding.UTF8.GetBytes(payload);
        var fields = new List<KeyValuePair<string, string>>();
        var pos = 0;

        while (pos < bytes.Length)
        {
            Assert.True(pos + 4 <= bytes.Length, $"TLV truncado na posição {pos}");
            var tag = Encoding.ASCII.GetString(bytes, pos, 2);
            var lengthText = Encoding.ASCII.GetString(bytes, pos + 2, 2);
            Assert.True(int.TryParse(lengthText, NumberStyles.None, CultureInfo.InvariantCulture, out var length),
                $"Tamanho inválido '{lengthText}' na tag {tag}");
            Assert.InRange(length, 1, 99);
            Assert.True(pos + 4 + length <= bytes.Length, $"Valor da tag {tag} passa do fim do payload");
            fields.Add(new(tag, Encoding.UTF8.GetString(bytes, pos + 4, length)));
            pos += 4 + length;
        }

        return fields;
    }

    public static string Single(List<KeyValuePair<string, string>> fields, string tag)
        => Assert.Single(fields, f => f.Key == tag).Value;

    /// <summary>CRC-16/CCITT-FALSE (poly 0x1021, init 0xFFFF), em maiúsculas com 4 dígitos.</summary>
    public static string Crc16(string text)
    {
        var crc = 0xFFFF;
        foreach (var b in Encoding.ASCII.GetBytes(text))
        {
            crc ^= b << 8;
            for (var i = 0; i < 8; i++)
            {
                crc = (crc & 0x8000) != 0 ? ((crc << 1) ^ 0x1021) & 0xFFFF : (crc << 1) & 0xFFFF;
            }
        }

        return crc.ToString("X4", CultureInfo.InvariantCulture);
    }

    public static string WithCrc(string bodyEndingIn6304) => bodyEndingIn6304 + Crc16(bodyEndingIn6304);
}
