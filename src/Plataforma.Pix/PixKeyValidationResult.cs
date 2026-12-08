namespace Plataforma.Pix;

/// <summary>Resultado da validação de uma chave Pix.</summary>
/// <param name="IsValid">Se a chave é válida.</param>
/// <param name="Type">Tipo detectado, ou <c>null</c> quando a chave é inválida.</param>
/// <param name="Normalized">
/// Chave no formato que vai para o payload (sem máscara, e-mail e EVP em minúsculas, CNPJ em maiúsculas),
/// ou <c>null</c> quando a chave é inválida.
/// </param>
public readonly record struct PixKeyValidationResult(bool IsValid, PixKeyType? Type, string? Normalized)
{
    internal static PixKeyValidationResult Invalid { get; } = new(false, null, null);

    internal static PixKeyValidationResult Valid(PixKeyType type, string normalized) => new(true, type, normalized);
}
