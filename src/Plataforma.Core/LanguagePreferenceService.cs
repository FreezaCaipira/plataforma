using System.Globalization;

namespace Plataforma.Core;

/// <summary>
/// Guarda o idioma de interface escolhido (um por escopo, em geral um por circuito ou requisição). Só aceita
/// os idiomas ligados em <c>Plataforma:Languages</c>.
/// </summary>
public sealed class LanguagePreferenceService
{
    /// <summary>Idioma base e padrão: pt-BR.</summary>
    public const string DefaultLanguage = UiTextCatalog.BaseLanguage;

    // Mapeia qualquer caixa para o código canônico. O valor chega de querystring, cookie e localStorage,
    // então "en-us" é uma entrada real; quem compara o código exato (FormatDateTime) cairia em pt-BR sem avisar.
    private readonly Dictionary<string, string> _canonicalLanguages;

    /// <summary>Cria o serviço com os idiomas ligados.</summary>
    /// <param name="enabledLanguages">Códigos dos idiomas ligados. Precisa incluir pt-BR. Repetidos são ignorados.</param>
    /// <exception cref="ArgumentException">Código inválido ou pt-BR ausente.</exception>
    public LanguagePreferenceService(IEnumerable<string> enabledLanguages)
    {
        ArgumentNullException.ThrowIfNull(enabledLanguages);

        var codes = EnabledLanguages.Normalize(enabledLanguages);
        _canonicalLanguages = codes.ToDictionary(c => c, c => c, StringComparer.OrdinalIgnoreCase);
        SupportedLanguages = codes.Select(c => (c, LabelFor(c))).ToList();
    }

    /// <summary>Disparado quando o idioma selecionado muda de fato.</summary>
    public event Action? Changed;

    /// <summary>Idioma selecionado, sempre um dos ligados. Começa em pt-BR.</summary>
    public string SelectedLanguage { get; private set; } = DefaultLanguage;

    /// <summary>Idiomas ligados, com o nome de cada um no próprio idioma (por exemplo "English (United States)").</summary>
    public IReadOnlyList<(string Code, string Label)> SupportedLanguages { get; }

    /// <summary>
    /// Seleciona o idioma. Vazio, desconhecido ou desligado volta para pt-BR, sem exceção, porque o valor
    /// vem de cookie ou URL controlados pelo usuário.
    /// </summary>
    /// <param name="language">Código do idioma, em qualquer caixa. Espaços nas pontas são ignorados.</param>
    public void SetLanguage(string? language)
    {
        var requested = string.IsNullOrWhiteSpace(language) ? DefaultLanguage : language.Trim();
        var normalized = _canonicalLanguages.GetValueOrDefault(requested, DefaultLanguage);

        if (string.Equals(SelectedLanguage, normalized, StringComparison.Ordinal))
        {
            return;
        }

        SelectedLanguage = normalized;
        Changed?.Invoke();
    }

    private static string LabelFor(string code)
    {
        var culture = CultureInfo.GetCultureInfo(code);
        var name = culture.NativeName;
        return name.Length == 0 ? code : char.ToUpper(name[0], culture) + name[1..];
    }
}
