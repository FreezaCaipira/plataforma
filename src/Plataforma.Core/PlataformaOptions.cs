using System.Globalization;
using Microsoft.Extensions.Options;

namespace Plataforma.Core;

/// <summary>Configuração da plataforma, lida da seção <c>Plataforma</c>.</summary>
public sealed class PlataformaOptions
{
    /// <summary>Nome da seção de configuração.</summary>
    public const string SectionName = "Plataforma";

    /// <summary>
    /// Idiomas ligados (<c>Plataforma:Languages</c>), por exemplo <c>["pt-BR", "en-US"]</c>. O pt-BR é obrigatório
    /// e serve de base. Sem configuração, só o pt-BR fica ligado.
    /// </summary>
    public string[]? Languages { get; set; }
}

/// <summary>Idiomas ligados, já validados e normalizados (<c>en-us</c> vira <c>en-US</c>), com pt-BR sempre presente.</summary>
internal sealed class EnabledLanguages
{
    internal EnabledLanguages(IReadOnlyList<string> codes) => Codes = codes;

    internal IReadOnlyList<string> Codes { get; }

    internal static EnabledLanguages From(PlataformaOptions options)
        => new(Normalize(options.Languages is { Length: > 0 } languages ? languages : [UiTextCatalog.BaseLanguage]));

    /// <summary>Normaliza as caixas e remove repetidos, mantendo a ordem. Código inválido lança <see cref="ArgumentException"/>.</summary>
    internal static IReadOnlyList<string> Normalize(IEnumerable<string> codes)
    {
        var result = new List<string>();
        foreach (var code in codes)
        {
            var canonical = TryCanonicalize(code)
                ?? throw new ArgumentException($"O idioma '{code}' não é um código de cultura válido.", nameof(codes));
            if (!result.Contains(canonical, StringComparer.Ordinal))
            {
                result.Add(canonical);
            }
        }

        if (!result.Contains(UiTextCatalog.BaseLanguage, StringComparer.Ordinal))
        {
            throw new ArgumentException($"O idioma {UiTextCatalog.BaseLanguage} é obrigatório.", nameof(codes));
        }

        return result;
    }

    /// <summary>Devolve o código no formato canônico da cultura (<c>en-US</c>), ou <c>null</c> se não for uma cultura válida.</summary>
    internal static string? TryCanonicalize(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        try
        {
            return CultureInfo.GetCultureInfo(code.Trim(), predefinedOnly: true).Name is { Length: > 0 } name ? name : null;
        }
        catch (CultureNotFoundException)
        {
            return null;
        }
    }
}

/// <summary>Valida <see cref="PlataformaOptions"/> no boot, com mensagens que dizem qual chave da configuração está errada.</summary>
internal sealed class PlataformaOptionsValidator : IValidateOptions<PlataformaOptions>
{
    public ValidateOptionsResult Validate(string? name, PlataformaOptions options)
    {
        if (options.Languages is not { Length: > 0 } languages)
        {
            return ValidateOptionsResult.Success; // sem configuração: só pt-BR
        }

        var errors = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var code in languages)
        {
            var canonical = EnabledLanguages.TryCanonicalize(code);
            if (canonical is null)
            {
                errors.Add($"Plataforma:Languages tem o código '{code}', que não é um código de cultura válido (exemplo: pt-BR).");
            }
            else if (!seen.Add(canonical))
            {
                errors.Add($"Plataforma:Languages repete o idioma '{canonical}'.");
            }
        }

        if (errors.Count == 0 && !seen.Contains(UiTextCatalog.BaseLanguage))
        {
            errors.Add($"Plataforma:Languages precisa incluir {UiTextCatalog.BaseLanguage}, que é o idioma base.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
