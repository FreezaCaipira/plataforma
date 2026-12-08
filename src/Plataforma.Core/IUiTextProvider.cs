namespace Plataforma.Core;

/// <summary>
/// Fornece os textos de interface de um pacote ou de um app. Cada provedor é registrado com
/// <c>AddUiTexts&lt;TProvider&gt;()</c> e o <see cref="UiTextCatalog"/> junta todos eles.
/// </summary>
public interface IUiTextProvider
{
    /// <summary>
    /// Devolve os textos no formato <c>idioma -&gt; chave -&gt; texto</c>. O idioma pt-BR é obrigatório e serve de base.
    /// Idiomas que não estão ligados em <c>Plataforma:Languages</c> são ignorados.
    /// </summary>
    /// <returns>Os textos do provedor, por idioma.</returns>
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> GetAllTexts();
}
