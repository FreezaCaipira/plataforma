namespace Plataforma.Pix.Tests;

// Fontes dos vetores:
// - CPF 529.982.247-25 e 111.444.777-35: CPFs válidos de uso corrente em documentação de validação (módulo 11).
// - CNPJ numérico 11.222.333/0001-81: exemplo clássico, válido pelo módulo 11.
// - CNPJ alfanumérico 12.ABC.345/01DE-35: exemplo divulgado pela Receita Federal (Nota Técnica COCAD/SUARA/RFB 49/2024),
//   conferido pelo cálculo passo a passo em https://validadorcnpj.com.br/calculo-digito-verificador-cnpj/
//   (valor do caractere = ASCII - 48; pesos 5..2,9..2 e 6..2,9..2).
// - EVP 123e4567-e12b-12d1-a456-426655440000: chave do exemplo do Manual de Padrões para Iniciação do Pix (BCB).
public class PixKeyValidatorTests
{
    [Theory]
    [InlineData("52998224725", "52998224725")]
    [InlineData("529.982.247-25", "52998224725")]
    [InlineData("  111.444.777-35  ", "11144477735")]
    public void Cpf_Valid_IsNormalizedToDigits(string input, string expected)
        => AssertValid(input, PixKeyType.Cpf, expected);

    [Theory]
    [InlineData("52998224724")] // dígito verificador errado
    [InlineData("11111111111")] // sequência repetida
    [InlineData("00000000000")]
    [InlineData("5299822472")]  // 10 dígitos
    [InlineData("529.982.247-2x")]
    public void Cpf_Invalid_IsRejected(string input) => AssertInvalid(input);

    [Theory]
    [InlineData("11222333000181", "11222333000181")]
    [InlineData("11.222.333/0001-81", "11222333000181")]
    public void Cnpj_Numeric_Valid_IsNormalized(string input, string expected)
        => AssertValid(input, PixKeyType.Cnpj, expected);

    [Theory]
    [InlineData("12ABC34501DE35", "12ABC34501DE35")]
    [InlineData("12.ABC.345/01DE-35", "12ABC34501DE35")]
    [InlineData("12.abc.345/01de-35", "12ABC34501DE35")]
    public void Cnpj_Alphanumeric_Valid_IsNormalizedToUppercase(string input, string expected)
        => AssertValid(input, PixKeyType.Cnpj, expected);

    [Theory]
    [InlineData("11222333000182")]    // DV errado
    [InlineData("12ABC34501DE36")]    // DV errado
    [InlineData("12ABC34501DEAB")]    // DV precisa ser numérico
    [InlineData("00000000000000")]    // sequência repetida
    [InlineData("11111111111111")]
    [InlineData("1122233300018")]     // 13 caracteres
    [InlineData("12ABC34501DE3")]
    public void Cnpj_Invalid_IsRejected(string input) => AssertInvalid(input);

    [Theory]
    [InlineData("+5511943214321", "+5511943214321")]
    [InlineData("+55 (11) 94321-4321", "+5511943214321")]
    [InlineData("+55 11 4321-4321", "+551143214321")] // fixo com 8 dígitos
    public void Phone_WithPlus55_IsNormalized(string input, string expected)
        => AssertValid(input, PixKeyType.Phone, expected);

    [Theory]
    [InlineData("11943214321")]       // sem +55 e com 11 dígitos: tratado como CPF, e este CPF é inválido
    [InlineData("+5411943214321")]    // outro país
    [InlineData("+55119432143")]      // curto demais
    [InlineData("+551194321432100")]  // longo demais
    [InlineData("+5501943214321")]    // DDD começando em 0
    [InlineData("+55119432143a1")]
    public void Phone_Invalid_IsRejected(string input) => AssertInvalid(input);

    [Theory]
    [InlineData("casal@exemplo.com.br", "casal@exemplo.com.br")]
    [InlineData("  Casal@Exemplo.COM ", "casal@exemplo.com")]
    public void Email_Valid_IsLowercased(string input, string expected)
        => AssertValid(input, PixKeyType.Email, expected);

    [Fact]
    public void Email_With77Chars_IsAccepted()
    {
        var email = new string('a', 77 - "@b.co".Length) + "@b.co";
        Assert.Equal(77, email.Length);
        AssertValid(email, PixKeyType.Email, email);
    }

    [Fact]
    public void Email_With78Chars_IsRejected()
        => AssertInvalid(new string('a', 78 - "@b.co".Length) + "@b.co");

    [Theory]
    [InlineData("casal.exemplo.com")]
    [InlineData("casal@exemplo")]
    [InlineData("@exemplo.com")]
    [InlineData("casal@@exemplo.com")]
    [InlineData("casal @exemplo.com")]
    public void Email_Invalid_IsRejected(string input) => AssertInvalid(input);

    [Theory]
    [InlineData("123e4567-e12b-12d1-a456-426655440000", "123e4567-e12b-12d1-a456-426655440000")]
    [InlineData("123E4567-E12B-12D1-A456-426655440000", "123e4567-e12b-12d1-a456-426655440000")]
    [InlineData("00000000-0000-0000-0000-000000000000", "00000000-0000-0000-0000-000000000000")] // sem exigir versão 4
    public void Evp_Valid_IsLowercased(string input, string expected)
        => AssertValid(input, PixKeyType.Random, expected);

    [Theory]
    [InlineData("123e4567e12b12d1a456426655440000")]       // sem hifens
    [InlineData("123e4567-e12b-12d1-a456-42665544000")]    // curto
    [InlineData("123e4567-e12b-12d1-a456-42665544000g")]   // não hexadecimal
    public void Evp_Invalid_IsRejected(string input) => AssertInvalid(input);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NullOrBlank_IsRejected(string? input) => AssertInvalid(input);

    private static void AssertValid(string? input, PixKeyType type, string normalized)
    {
        var result = PixKeyValidator.Validate(input);
        Assert.True(result.IsValid, $"'{input}' deveria ser válida");
        Assert.Equal(type, result.Type);
        Assert.Equal(normalized, result.Normalized);
    }

    private static void AssertInvalid(string? input)
    {
        var result = PixKeyValidator.Validate(input);
        Assert.False(result.IsValid, $"'{input}' deveria ser inválida");
        Assert.Null(result.Type);
        Assert.Null(result.Normalized);
    }
}
