namespace Plataforma.Core;

/// <summary>
/// Os provedores de texto não formam um catálogo válido (chave duplicada, provedor sem pt-BR, chave órfã ou
/// chave em branco). É lançada no boot, com todos os problemas encontrados de uma vez.
/// </summary>
public sealed class UiTextCatalogException : InvalidOperationException
{
    /// <summary>Cria a exceção a partir da lista de problemas.</summary>
    /// <param name="errors">Um texto por problema encontrado.</param>
    public UiTextCatalogException(IReadOnlyList<string> errors)
        : base("O catálogo de textos é inválido:" + Environment.NewLine + string.Join(Environment.NewLine, errors.Select(e => "- " + e)))
    {
        Errors = errors;
    }

    /// <summary>Os problemas encontrados, um texto por problema.</summary>
    public IReadOnlyList<string> Errors { get; }
}
