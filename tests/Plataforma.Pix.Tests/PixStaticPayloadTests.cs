using System.Globalization;
using System.Text;

namespace Plataforma.Pix.Tests;

public class PixStaticPayloadTests
{
    private const string PhoneKey = "+5511943214321";

    // ---- Vetores de CRC ------------------------------------------------------------------------------------------
    // Fontes:
    // - "123456789" -> 29B1: valor de verificação padrão do CRC-16/CCITT-FALSE (catálogo de CRCs).
    // - Exemplo do Manual de Padrões para Iniciação do Pix (BCB), QR estático "Fulano de Tal", CRC 1D3D. Texto conforme
    //   reproduzido na documentação da biblioteca pix_brcode (https://pix-brcode.hexdocs.pm/PixBrcode.html).
    // - Exemplo de PIX estático (seção 6.1 do Manual), CRC 170E, conforme
    //   https://gist.github.com/matheusb-comp/1efa205b3c0ffd7af1e8ce63a10e02dc

    [Fact]
    public void Crc16_StandardCheckValue()
        => Assert.Equal(0x29B1, PixCrc16.Compute("123456789"u8));

    [Fact]
    public void Crc16_MatchesManualFulanoDeTalExample()
    {
        const string body = "00020126580014br.gov.bcb.pix0136123e4567-e12b-12d1-a456-4266554400005204000053039865802BR5913Fulano de Tal6008BRASILIA62070503***6304";
        Assert.Equal("1D3D", PixCrc16.Compute(Encoding.ASCII.GetBytes(body)).ToString("X4", CultureInfo.InvariantCulture));
        Assert.Equal("1D3D", TlvParser.Crc16(body));
    }

    // ---- Caminho feliz -------------------------------------------------------------------------------------------

    [Fact]
    public void Build_ProducesExpectedPayload_ForSimpleInput()
    {
        var payload = PixStaticPayload.Build(PhoneKey, "EMPRESA", "BRASILIA", 66.66m);

        const string body = "000201" + "010211"
            + "2636" + "0014br.gov.bcb.pix" + "0114+5511943214321"
            + "52040000" + "5303986" + "540566.66" + "5802BR"
            + "5907EMPRESA" + "6008BRASILIA" + "62070503***" + "6304";
        Assert.Equal(TlvParser.WithCrc(body), payload);
    }

    [Fact]
    public void Build_JoaoEMaria_IsParsedTagByTag()
    {
        var payload = PixStaticPayload.Build("529.982.247-25", "João & Maria", "São Paulo", 150m);

        var fields = TlvParser.Parse(payload);
        Assert.Equal(["00", "01", "26", "52", "53", "54", "58", "59", "60", "62", "63"], fields.Select(f => f.Key));
        Assert.Equal("01", TlvParser.Single(fields, "00"));
        Assert.Equal("11", TlvParser.Single(fields, "01"));

        var account = TlvParser.Parse(TlvParser.Single(fields, "26"));
        Assert.Equal("br.gov.bcb.pix", TlvParser.Single(account, "00"));
        Assert.Equal("52998224725", TlvParser.Single(account, "01")); // chave normalizada

        Assert.Equal("0000", TlvParser.Single(fields, "52"));
        Assert.Equal("986", TlvParser.Single(fields, "53"));
        Assert.Equal("150.00", TlvParser.Single(fields, "54"));
        Assert.Equal("BR", TlvParser.Single(fields, "58"));
        Assert.Equal("JOAO MARIA", TlvParser.Single(fields, "59"));
        Assert.Equal("SAO PAULO", TlvParser.Single(fields, "60"));

        var additional = TlvParser.Parse(TlvParser.Single(fields, "62"));
        Assert.Equal("***", TlvParser.Single(additional, "05"));

        // O CRC é o último campo e confere com um cálculo independente.
        Assert.EndsWith("6304" + fields[^1].Value, payload);
        Assert.Equal(TlvParser.Crc16(payload[..^4]), TlvParser.Single(fields, "63"));
    }

    [Fact]
    public void Build_UsesCustomTxid()
    {
        var payload = PixStaticPayload.Build(PhoneKey, "Casal", "Recife", 10m, "PEDIDO123");

        var additional = TlvParser.Parse(TlvParser.Single(TlvParser.Parse(payload), "62"));
        Assert.Equal("PEDIDO123", TlvParser.Single(additional, "05"));
        Assert.Contains("62130509PEDIDO123", payload);
    }

    // ---- Sanitização do nome e da cidade (DQ-002) ----------------------------------------------------------------

    [Theory]
    [InlineData("João & Maria", "JOAO MARIA")]
    [InlineData("  Ação   Única-Maçã.  ", "ACAO UNICAMACA")]
    [InlineData("Straße Møller", "STRAE MLLER")] // letras não ASCII saem, o ß e o ø não decompõem
    [InlineData("Ana-Clara & Joao 2026", "ANACLARA JOAO 2026")]
    public void Build_SanitizesReceiverName(string input, string expected)
    {
        var fields = TlvParser.Parse(PixStaticPayload.Build(PhoneKey, input, "Recife", 1m));
        Assert.Equal(expected, TlvParser.Single(fields, "59"));
    }

    [Fact]
    public void Build_CleansBeforeCutting_NameLimitIs25()
    {
        // Depois de limpar: "JOAO E MARIA DA SILVA SAURO REX" (>25). Corte em 25 deixa "JOAO E MARIA DA SILVA SAU".
        var fields = TlvParser.Parse(PixStaticPayload.Build(PhoneKey, "João   &   E Maria da Silva Sauro Rex", "Recife", 1m));
        var name = TlvParser.Single(fields, "59");
        Assert.Equal("JOAO E MARIA DA SILVA SAU", name);
        Assert.Equal(25, name.Length);
    }

    [Fact]
    public void Build_TrimsTrailingSpaceLeftByTheCut()
    {
        // "AAAAAAAAAAAAAAAAAAAAAAAA BBB": o corte em 25 cairia em "AAAA...A " (24 A + espaço).
        var fields = TlvParser.Parse(PixStaticPayload.Build(PhoneKey, new string('a', 24) + " bbb", "Recife", 1m));
        Assert.Equal(new string('A', 24), TlvParser.Single(fields, "59"));
    }

    [Theory]
    [InlineData("São Paulo", "SAO PAULO")]
    [InlineData("Rio de Janeiro Grande", "RIO DE JANEIRO")] // corte em 15 deixaria um espaço no fim
    [InlineData("Florianópolis do Sul", "FLORIANOPOLIS D")]
    public void Build_SanitizesCity(string input, string expected)
    {
        var fields = TlvParser.Parse(PixStaticPayload.Build(PhoneKey, "Casal", input, 1m));
        Assert.Equal(expected, TlvParser.Single(fields, "60"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("& - .")]
    public void Build_EmptyCityAfterCleaning_FallsBackToBrasil(string? city)
    {
        var fields = TlvParser.Parse(PixStaticPayload.Build(PhoneKey, "Casal", city, 1m));
        Assert.Equal("BRASIL", TlvParser.Single(fields, "60"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("&&& --- ...")]
    public void Build_EmptyNameAfterCleaning_Throws(string name)
        => Assert.Throws<ArgumentException>(() => PixStaticPayload.Build(PhoneKey, name, "Recife", 1m));

    [Fact]
    public void Build_NullName_Throws()
        => Assert.ThrowsAny<ArgumentException>(() => PixStaticPayload.Build(PhoneKey, null!, "Recife", 1m));

    // ---- Bytes UTF-8 (DQ-003) ------------------------------------------------------------------------------------

    [Fact]
    public void Build_OutputIsAscii_SoBytesAndCharsCoincide()
    {
        var payload = PixStaticPayload.Build("casal@exemplo.com", "Ação Única & Çedilha Ñandú", "São José dos Pinhais", 99.9m);

        Assert.All(payload, c => Assert.InRange(c, ' ', '~'));
        Assert.Equal(payload.Length, Encoding.UTF8.GetByteCount(payload));

        // Cada campo de nível superior tem o tamanho igual ao número de bytes UTF-8 do valor.
        foreach (var field in TlvParser.Parse(payload))
        {
            Assert.Equal(field.Value.Length, Encoding.UTF8.GetByteCount(field.Value));
        }
    }

    // ---- Chave (DQ-003, DQ-004) ----------------------------------------------------------------------------------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("52998224724")]
    [InlineData("nao-e-chave")]
    public void Build_InvalidKey_Throws(string? key)
        => Assert.ThrowsAny<ArgumentException>(() => PixStaticPayload.Build(key!, "Casal", "Recife", 1m));

    [Fact]
    public void Build_UsesNormalizedKey()
    {
        var fields = TlvParser.Parse(PixStaticPayload.Build("  Casal@Exemplo.COM ", "Casal", "Recife", 1m));
        var account = TlvParser.Parse(TlvParser.Single(fields, "26"));
        Assert.Equal("casal@exemplo.com", TlvParser.Single(account, "01"));
    }

    [Fact]
    public void Build_LongestEmail_FitsMerchantAccountField()
    {
        var email = new string('a', 77 - "@b.co".Length) + "@b.co";
        var fields = TlvParser.Parse(PixStaticPayload.Build(email, "Casal", "Recife", 1m));

        var account = TlvParser.Single(fields, "26");
        Assert.Equal(99, Encoding.UTF8.GetByteCount(account));
        Assert.Equal(email, TlvParser.Single(TlvParser.Parse(account), "01"));
    }

    // ---- Valor (DQ-003) ------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("1", "1.00")]
    [InlineData("10.5", "10.50")]
    [InlineData("0.01", "0.01")]
    [InlineData("1234.56", "1234.56")]
    [InlineData("1.5000", "1.50")] // zeros à direita não são "casas decimais" a mais
    [InlineData("9999999999.99", "9999999999.99")] // 13 caracteres
    public void Build_FormatsAmountWithTwoDecimals(string amount, string expected)
    {
        var fields = TlvParser.Parse(PixStaticPayload.Build(PhoneKey, "Casal", "Recife", decimal.Parse(amount, CultureInfo.InvariantCulture)));
        Assert.Equal(expected, TlvParser.Single(fields, "54"));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("-0.01")]
    [InlineData("1.005")]        // 3 casas: nunca arredondar dinheiro em silêncio
    [InlineData("0.001")]
    [InlineData("10000000000")]  // campo 54 com 14 caracteres
    public void Build_InvalidAmount_Throws(string amount)
        => Assert.Throws<ArgumentOutOfRangeException>(() =>
            PixStaticPayload.Build(PhoneKey, "Casal", "Recife", decimal.Parse(amount, CultureInfo.InvariantCulture)));

    [Fact]
    public void Build_AmountIgnoresCurrentCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("pt-BR");
            var fields = TlvParser.Parse(PixStaticPayload.Build(PhoneKey, "Casal", "Recife", 1234.5m));
            Assert.Equal("1234.50", TlvParser.Single(fields, "54"));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    // ---- txid (DQ-003) -------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("")]
    [InlineData("a-b")]
    [InlineData("com espaco")]
    [InlineData("acentuaçao")]
    [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZ")] // 26 caracteres
    public void Build_InvalidTxid_Throws(string txid)
        => Assert.Throws<ArgumentException>(() => PixStaticPayload.Build(PhoneKey, "Casal", "Recife", 1m, txid));

    [Fact]
    public void Build_NullTxid_Throws()
        => Assert.ThrowsAny<ArgumentException>(() => PixStaticPayload.Build(PhoneKey, "Casal", "Recife", 1m, null!));

    [Fact]
    public void Build_Txid25Chars_IsAccepted()
    {
        var txid = new string('A', 25);
        var fields = TlvParser.Parse(PixStaticPayload.Build(PhoneKey, "Casal", "Recife", 1m, txid));
        Assert.Equal(txid, TlvParser.Single(TlvParser.Parse(TlvParser.Single(fields, "62")), "05"));
    }
}
