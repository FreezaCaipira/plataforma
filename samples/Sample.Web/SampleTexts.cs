using Plataforma.Core;

namespace Sample.Web;

/// <summary>Textos do sample, registrados com <c>AddUiTexts&lt;SampleTexts&gt;()</c>.</summary>
internal sealed class SampleTexts : IUiTextProvider
{
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> GetAllTexts()
        => new Dictionary<string, IReadOnlyDictionary<string, string>>
        {
            ["pt-BR"] = new Dictionary<string, string>
            {
                ["Sample.Title"] = "Plataforma: exemplo",
                ["Sample.Greeting"] = "Este texto vem do Plataforma.Core.",
                ["Sample.ChooseLanguage"] = "Idioma",
            },
            ["en-US"] = new Dictionary<string, string>
            {
                ["Sample.Title"] = "Platform: sample",
                ["Sample.Greeting"] = "This text comes from Plataforma.Core.",
                ["Sample.ChooseLanguage"] = "Language",
            },
        };
}
