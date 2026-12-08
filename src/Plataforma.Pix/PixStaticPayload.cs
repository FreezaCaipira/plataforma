using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Plataforma.Pix;

/// <summary>Gera o payload do Pix estático (BR Code, "copia e cola"), a partir do qual se desenha o QR.</summary>
public static partial class PixStaticPayload
{
    private const int MaxNameLength = 25;
    private const int MaxCityLength = 15;
    private const int MaxAmountFieldLength = 13;
    private const string DefaultCity = "BRASIL";

    /// <summary>Valor padrão do txid quando o recebedor não usa conciliação ("***").</summary>
    public const string DefaultTxid = "***";

    [GeneratedRegex("^[A-Za-z0-9]{1,25}$")]
    private static partial Regex TxidRegex();

    /// <summary>
    /// Monta o payload do Pix estático com valor fixo.
    /// </summary>
    /// <param name="pixKey">Chave Pix do recebedor. É validada e a forma normalizada vai para o payload.</param>
    /// <param name="receiverName">
    /// Nome do recebedor. Acentos saem, vira maiúsculas e só ficam <c>A-Z</c>, <c>0-9</c> e espaço (até 25 caracteres).
    /// </param>
    /// <param name="city">Cidade do recebedor, com a mesma limpeza (até 15 caracteres). Vazia vira "BRASIL".</param>
    /// <param name="amount">Valor em reais. Precisa ser maior que zero, ter no máximo 2 casas decimais e caber em 13 caracteres.</param>
    /// <param name="txid">Identificador da transação (1 a 25 letras ou dígitos). O padrão é <c>***</c>.</param>
    /// <returns>O texto do "copia e cola", com o CRC16 no fim.</returns>
    /// <exception cref="ArgumentException">Chave inválida, nome vazio depois da limpeza ou txid inválido.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Valor menor ou igual a zero, com mais de 2 casas ou grande demais.</exception>
    public static string Build(string pixKey, string receiverName, string? city, decimal amount, string txid = DefaultTxid)
    {
        var key = PixKeyValidator.Validate(pixKey);
        if (!key.IsValid)
        {
            throw new ArgumentException("Chave Pix inválida.", nameof(pixKey));
        }

        var name = PixText.Sanitize(receiverName, MaxNameLength);
        if (name.Length == 0)
        {
            throw new ArgumentException("O nome do recebedor fica vazio depois da limpeza.", nameof(receiverName));
        }

        var cityText = PixText.Sanitize(city, MaxCityLength);
        if (cityText.Length == 0)
        {
            cityText = DefaultCity;
        }

        var amountText = FormatAmount(amount);

        if (txid is null || (txid != DefaultTxid && !TxidRegex().IsMatch(txid)))
        {
            throw new ArgumentException("O txid deve ter de 1 a 25 letras ou dígitos.", nameof(txid));
        }

        var merchantAccount = Tlv("00", "br.gov.bcb.pix") + Tlv("01", key.Normalized!);

        var body = Tlv("00", "01")
            + Tlv("01", "11") // estático, reutilizável
            + Tlv("26", merchantAccount)
            + Tlv("52", "0000")
            + Tlv("53", "986")
            + Tlv("54", amountText)
            + Tlv("58", "BR")
            + Tlv("59", name)
            + Tlv("60", cityText)
            + Tlv("62", Tlv("05", txid))
            + "6304";

        var crc = PixCrc16.Compute(Encoding.ASCII.GetBytes(body));
        return body + crc.ToString("X4", CultureInfo.InvariantCulture);
    }

    private static string FormatAmount(decimal amount)
    {
        if (amount <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "O valor deve ser maior que zero.");
        }

        if (decimal.Round(amount, 2) != amount)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "O valor deve ter no máximo 2 casas decimais.");
        }

        var text = amount.ToString("F2", CultureInfo.InvariantCulture);
        if (text.Length > MaxAmountFieldLength)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "O valor não cabe no campo 54 (13 caracteres).");
        }

        return text;
    }

    // O tamanho de cada campo é medido em bytes UTF-8, como o padrão exige. Depois da limpeza tudo é ASCII
    // e bytes e caracteres coincidem, mas a medição fica correta mesmo que isso mude.
    private static string Tlv(string id, string value)
    {
        var length = Encoding.UTF8.GetByteCount(value);
        if (length is < 1 or > 99)
        {
            throw new InvalidOperationException($"O campo {id} tem {length} bytes; o padrão aceita de 1 a 99.");
        }

        return string.Create(CultureInfo.InvariantCulture, $"{id}{length:D2}{value}");
    }
}
