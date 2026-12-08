using System.Text.RegularExpressions;

namespace Plataforma.Pix;

/// <summary>
/// Valida e normaliza chaves Pix: CPF, CNPJ (numérico e alfanumérico), e-mail, telefone (+55) e chave aleatória (EVP).
/// </summary>
public static partial class PixKeyValidator
{
    private const int MaxEmailLength = 77;

    // 11 dígitos, com ou sem máscara.
    [GeneratedRegex(@"^\d{3}\.?\d{3}\.?\d{3}-?\d{2}$")]
    private static partial Regex CpfRegex();

    // 12 posições [0-9A-Z] e 2 dígitos verificadores numéricos, com ou sem máscara.
    [GeneratedRegex(@"^[0-9A-Za-z]{2}\.?[0-9A-Za-z]{3}\.?[0-9A-Za-z]{3}/?[0-9A-Za-z]{4}-?\d{2}$")]
    private static partial Regex CnpjRegex();

    // Aceita espaços, parênteses e hífen. Exige +55, DDD (10 a 99) e 8 ou 9 dígitos.
    [GeneratedRegex(@"^\+55[1-9]\d\d{8,9}$")]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(@"^[A-Za-z0-9._%+\-]+@[A-Za-z0-9\-]+(\.[A-Za-z0-9\-]+)*\.[A-Za-z0-9\-]+$")]
    private static partial Regex EmailRegex();

    // UUID 8-4-4-4-12. Não exige o nibble de versão 4: chaves antigas não garantem isso.
    [GeneratedRegex(@"^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$")]
    private static partial Regex EvpRegex();

    /// <summary>Valida <paramref name="key"/> e devolve o tipo detectado e a forma normalizada.</summary>
    /// <param name="key">Chave digitada pelo usuário. Espaços nas pontas são ignorados.</param>
    /// <returns>O resultado. Quando válida, use <see cref="PixKeyValidationResult.Normalized"/> no payload.</returns>
    public static PixKeyValidationResult Validate(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return PixKeyValidationResult.Invalid;
        }

        var value = key.Trim();

        if (value.Contains('@'))
        {
            return ValidateEmail(value);
        }

        if (value.StartsWith('+'))
        {
            return ValidatePhone(value);
        }

        if (EvpRegex().IsMatch(value))
        {
            return PixKeyValidationResult.Valid(PixKeyType.Random, value.ToLowerInvariant());
        }

        if (CpfRegex().IsMatch(value))
        {
            var digits = StripMask(value);
            return IsValidCpf(digits)
                ? PixKeyValidationResult.Valid(PixKeyType.Cpf, digits)
                : PixKeyValidationResult.Invalid;
        }

        if (CnpjRegex().IsMatch(value))
        {
            var chars = StripMask(value).ToUpperInvariant();
            return IsValidCnpj(chars)
                ? PixKeyValidationResult.Valid(PixKeyType.Cnpj, chars)
                : PixKeyValidationResult.Invalid;
        }

        return PixKeyValidationResult.Invalid;
    }

    private static PixKeyValidationResult ValidateEmail(string value)
    {
        if (value.Length > MaxEmailLength || !EmailRegex().IsMatch(value) || value.Contains(".."))
        {
            return PixKeyValidationResult.Invalid;
        }

        return PixKeyValidationResult.Valid(PixKeyType.Email, value.ToLowerInvariant());
    }

    private static PixKeyValidationResult ValidatePhone(string value)
    {
        var compact = new string(value.Where(c => c is not (' ' or '(' or ')' or '-')).ToArray());
        return PhoneRegex().IsMatch(compact)
            ? PixKeyValidationResult.Valid(PixKeyType.Phone, compact)
            : PixKeyValidationResult.Invalid;
    }

    private static string StripMask(string value)
        => new(value.Where(c => c is not ('.' or '/' or '-')).ToArray());

    private static bool IsValidCpf(string digits)
    {
        if (AllSame(digits))
        {
            return false;
        }

        return CheckDigit(digits, 9, 10) == digits[9] - '0'
            && CheckDigit(digits, 10, 11) == digits[10] - '0';

        // Módulo 11 com pesos decrescentes a partir de firstWeight.
        static int CheckDigit(string d, int count, int firstWeight)
        {
            var sum = 0;
            for (var i = 0; i < count; i++)
            {
                sum += (d[i] - '0') * (firstWeight - i);
            }

            var remainder = sum % 11;
            return remainder < 2 ? 0 : 11 - remainder;
        }
    }

    // Valor de cada caractere = código ASCII - 48 (IN RFB 2.229/2024). Para CNPJ numérico dá o mesmo resultado do cálculo antigo.
    private static bool IsValidCnpj(string chars)
    {
        if (chars.Length != 14 || AllSame(chars))
        {
            return false;
        }

        return CheckDigit(chars, 12) == chars[12] - '0'
            && CheckDigit(chars, 13) == chars[13] - '0';

        // Pesos 2..9 da direita para a esquerda, recomeçando em 2.
        static int CheckDigit(string c, int count)
        {
            var sum = 0;
            for (var i = 0; i < count; i++)
            {
                var weight = ((count - 1 - i) % 8) + 2;
                sum += (c[i] - '0') * weight;
            }

            var remainder = sum % 11;
            return remainder < 2 ? 0 : 11 - remainder;
        }
    }

    private static bool AllSame(string value) => value.All(c => c == value[0]);
}
