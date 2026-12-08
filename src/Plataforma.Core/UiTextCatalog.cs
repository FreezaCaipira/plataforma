using System.Collections.Frozen;

namespace Plataforma.Core;

/// <summary>
/// Catálogo imutável com os textos de todos os provedores, por idioma ligado. É montado uma vez no boot
/// (<see cref="Build"/>) e compartilhado por todos os escopos.
/// </summary>
public sealed class UiTextCatalog
{
    /// <summary>Idioma base. Todo provedor precisa ter pt-BR, que também é o fallback em tempo de execução.</summary>
    public const string BaseLanguage = "pt-BR";

    private readonly FrozenDictionary<string, FrozenDictionary<string, string>> _byLanguage;

    private UiTextCatalog(FrozenDictionary<string, FrozenDictionary<string, string>> byLanguage)
    {
        _byLanguage = byLanguage;
        Statistics = byLanguage.ToFrozenDictionary(p => p.Key, p => p.Value.Count, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Quantidade de chaves por idioma ligado.</summary>
    public IReadOnlyDictionary<string, int> Statistics { get; }

    /// <summary>
    /// Monta o catálogo e valida os provedores. Falha com <see cref="UiTextCatalogException"/> listando todos os problemas:
    /// provedor sem pt-BR, chave em branco, chave duplicada (sem diferenciar maiúsculas, em idioma ligado, dentro
    /// do provedor ou entre provedores) e chave órfã (existe num idioma ligado e não existe em pt-BR no mesmo provedor).
    /// Tradução faltando não é erro: em tempo de execução o texto cai para pt-BR.
    /// </summary>
    /// <param name="providers">Todos os provedores registrados.</param>
    /// <param name="enabledLanguages">Idiomas ligados (inclui pt-BR). Textos de outros idiomas são ignorados.</param>
    /// <returns>O catálogo pronto para consulta.</returns>
    /// <exception cref="UiTextCatalogException">Os provedores não formam um catálogo válido.</exception>
    public static UiTextCatalog Build(IEnumerable<IUiTextProvider> providers, IReadOnlyCollection<string> enabledLanguages)
    {
        ArgumentNullException.ThrowIfNull(providers);
        ArgumentNullException.ThrowIfNull(enabledLanguages);

        var errors = new List<string>();
        var merged = enabledLanguages.ToDictionary(
            l => l,
            _ => new Dictionary<string, (string Text, string Provider)>(StringComparer.OrdinalIgnoreCase),
            StringComparer.OrdinalIgnoreCase);

        foreach (var provider in providers)
        {
            var name = provider.GetType().Name;
            var texts = new Dictionary<string, IReadOnlyDictionary<string, string>>(
                provider.GetAllTexts(), StringComparer.OrdinalIgnoreCase);

            if (!texts.TryGetValue(BaseLanguage, out var baseTexts))
            {
                errors.Add($"O provedor {name} não tem textos em {BaseLanguage}, que é obrigatório.");
                continue;
            }

            var baseKeys = new HashSet<string>(baseTexts.Keys, StringComparer.OrdinalIgnoreCase);

            foreach (var language in enabledLanguages)
            {
                if (!texts.TryGetValue(language, out var languageTexts))
                {
                    continue;
                }

                var target = merged[language];
                foreach (var (key, text) in languageTexts)
                {
                    if (string.IsNullOrWhiteSpace(key))
                    {
                        errors.Add($"O provedor {name} tem uma chave em branco em {language}.");
                        continue;
                    }

                    if (!string.Equals(language, BaseLanguage, StringComparison.OrdinalIgnoreCase) && !baseKeys.Contains(key))
                    {
                        errors.Add($"A chave '{key}' do provedor {name} existe em {language} e não existe em {BaseLanguage}.");
                        continue;
                    }

                    if (target.TryGetValue(key, out var existing))
                    {
                        errors.Add($"A chave '{key}' está duplicada em {language}: {existing.Provider} e {name}.");
                        continue;
                    }

                    target[key] = (text, name);
                }
            }
        }

        if (errors.Count > 0)
        {
            throw new UiTextCatalogException(errors);
        }

        var frozen = merged.ToFrozenDictionary(
            p => p.Key,
            p => p.Value.ToFrozenDictionary(k => k.Key, k => k.Value.Text, StringComparer.OrdinalIgnoreCase),
            StringComparer.OrdinalIgnoreCase);

        return new UiTextCatalog(frozen);
    }

    /// <summary>Procura o texto de <paramref name="key"/> em <paramref name="language"/>, sem fallback.</summary>
    /// <param name="language">Código do idioma, por exemplo <c>en-US</c>.</param>
    /// <param name="key">Chave do texto, por exemplo <c>Nav.Home</c>.</param>
    /// <param name="text">O texto encontrado.</param>
    /// <returns><c>true</c> se o idioma está ligado e a chave existe nele.</returns>
    public bool TryGetText(string language, string key, out string text)
    {
        if (_byLanguage.TryGetValue(language, out var map) && map.TryGetValue(key, out var found))
        {
            text = found;
            return true;
        }

        text = string.Empty;
        return false;
    }

    /// <summary>Lista as chaves de <paramref name="language"/>. Idioma desconhecido ou desligado devolve vazio.</summary>
    /// <param name="language">Código do idioma.</param>
    /// <returns>As chaves existentes no idioma.</returns>
    public IEnumerable<string> GetKeys(string language)
        => _byLanguage.TryGetValue(language, out var map) ? map.Keys : [];
}
