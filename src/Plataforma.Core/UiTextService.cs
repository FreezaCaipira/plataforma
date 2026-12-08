using System.Globalization;

namespace Plataforma.Core;

/// <summary>
/// Texto de interface por chave e idioma. Uso no razor: <c>@Ui["Dominio.Chave"]</c>. Uso em service:
/// <c>_ui.Get("Dominio.Chave", args)</c>. Lê o idioma do <see cref="LanguagePreferenceService"/> e os textos do
/// <see cref="UiTextCatalog"/>.
/// </summary>
public sealed class UiTextService
{
    private readonly LanguagePreferenceService _language;
    private readonly UiTextCatalog _catalog;

    /// <summary>Cria o serviço sobre um idioma e um catálogo.</summary>
    /// <param name="language">Preferência de idioma do escopo atual.</param>
    /// <param name="catalog">Catálogo com os textos de todos os provedores.</param>
    public UiTextService(LanguagePreferenceService language, UiTextCatalog catalog)
    {
        _language = language;
        _catalog = catalog;
    }

    /// <summary>Atalho de <see cref="Get"/> sem argumentos, para <c>@Ui["Chave"]</c>.</summary>
    /// <param name="key">Chave do texto.</param>
    public string this[string key] => Get(key);

    /// <summary>
    /// Devolve o texto da chave. Procura no idioma atual, depois em pt-BR e, se não achar, devolve a própria chave.
    /// Chave vazia devolve texto vazio. Com <paramref name="args"/>, aplica <see cref="string.Format(IFormatProvider, string, object[])"/>
    /// com cultura invariante.
    /// </summary>
    /// <param name="key">Chave do texto.</param>
    /// <param name="args">Argumentos do formato, opcionais.</param>
    /// <returns>O texto traduzido, o texto em pt-BR ou a chave.</returns>
    public string Get(string key, params object[] args)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return string.Empty;
        }

        if (_catalog.TryGetText(_language.SelectedLanguage, key, out var value)
            || _catalog.TryGetText(UiTextCatalog.BaseLanguage, key, out value))
        {
            return args.Length > 0 ? string.Format(CultureInfo.InvariantCulture, value, args) : value;
        }

        return key;
    }

    /// <summary>
    /// Formata uma data conforme o idioma. Formatos: <c>DateDefault</c> (dd/MM), <c>TimeDefault</c> (HH:mm),
    /// <c>DateTimeDefault</c> (dd/MM HH:mm), <c>DateTimeFullShort</c> (dia da semana abreviado + data e hora),
    /// <c>DateTimeShortCompact</c> (dd/MM/yy HH:mm), <c>DateTimeFull</c>, <c>DateTimeFullLong</c>, <c>DateLong</c> e
    /// <c>DateWeekday</c>. Formato desconhecido usa o padrão geral ("g"). Data <c>default</c> devolve texto vazio.
    /// </summary>
    /// <param name="dateTime">Data a formatar.</param>
    /// <param name="formatKey">Nome do formato.</param>
    /// <returns>A data formatada.</returns>
    public string FormatDateTime(DateTime dateTime, string formatKey)
    {
        if (dateTime == default)
        {
            return string.Empty;
        }

        var language = _language.SelectedLanguage;

        var pattern = formatKey switch
        {
            "DateDefault" => "dd/MM",
            "TimeDefault" => "HH:mm",
            "DateTimeDefault" => "dd/MM HH:mm",
            "DateTimeFullShort" => "ddd, dd/MM HH:mm",
            "DateTimeShortCompact" => "dd/MM/yy HH:mm",
            "DateTimeFull" => language switch
            {
                "en-US" => "MM/dd/yyyy 'at' HH:mm",
                "es-ES" => "dd/MM/yyyy 'a las' HH:mm",
                _ => "dd/MM/yyyy 'às' HH:mm",
            },
            "DateTimeFullLong" => language switch
            {
                "en-US" => "dddd, MM/dd/yyyy 'at' HH:mm",
                "es-ES" => "dddd, dd/MM/yyyy 'a las' HH:mm",
                _ => "dddd, dd/MM/yyyy 'às' HH:mm",
            },
            "DateLong" => language switch
            {
                "en-US" => "dddd, MMMM dd",
                _ => "dddd, dd 'de' MMMM",
            },
            "DateWeekday" => "ddd dd/MM",
            _ => "g",
        };

        // Formatos com nome de dia ou mês seguem a cultura do idioma; os demais usam a cultura invariante.
        var culture = formatKey is "DateTimeFullShort" or "DateTimeFullLong" or "DateLong" or "DateWeekday"
            ? language switch
            {
                "en-US" => CultureInfo.GetCultureInfo("en-US"),
                "es-ES" => CultureInfo.GetCultureInfo("es-ES"),
                _ => CultureInfo.GetCultureInfo("pt-BR"),
            }
            : CultureInfo.InvariantCulture;

        var formatted = dateTime.ToString(pattern, culture);
        return formatKey == "DateLong" && formatted.Length > 0
            ? char.ToUpper(formatted[0], culture) + formatted[1..]
            : formatted;
    }

    /// <summary>Indica se a chave existe no idioma atual ou em pt-BR.</summary>
    /// <param name="key">Chave do texto.</param>
    /// <returns><c>true</c> se <see cref="Get"/> encontraria um texto para a chave.</returns>
    public bool ContainsKey(string key)
        => _catalog.TryGetText(_language.SelectedLanguage, key, out _)
           || _catalog.TryGetText(UiTextCatalog.BaseLanguage, key, out _);

    /// <summary>Lista as chaves de um idioma ligado. Idioma desconhecido devolve vazio.</summary>
    /// <param name="language">Código do idioma. Padrão: pt-BR.</param>
    /// <returns>As chaves do idioma.</returns>
    public IEnumerable<string> GetAllKeys(string language = UiTextCatalog.BaseLanguage) => _catalog.GetKeys(language);

    /// <summary>Quantidade de chaves por idioma ligado, para ver a cobertura das traduções.</summary>
    /// <returns>Dicionário idioma -&gt; quantidade de chaves.</returns>
    public IReadOnlyDictionary<string, int> GetStatistics() => _catalog.Statistics;
}
