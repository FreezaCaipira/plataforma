using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Plataforma.Core.Tests;

/// <summary>Provedor de textos montado em memória, para os testes do catálogo.</summary>
internal sealed class FakeUiTextProvider : IUiTextProvider
{
    // Comparador ordinal de propósito: permite montar chaves que só diferem na caixa.
    private readonly Dictionary<string, Dictionary<string, string>> _texts = new(StringComparer.Ordinal);

    public FakeUiTextProvider Add(string language, string key, string text)
    {
        if (!_texts.TryGetValue(language, out var map))
        {
            map = new Dictionary<string, string>(StringComparer.Ordinal);
            _texts[language] = map;
        }

        map[key] = text;
        return this;
    }

    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> GetAllTexts()
        => _texts.ToDictionary(p => p.Key, p => (IReadOnlyDictionary<string, string>)p.Value);
}

/// <summary>Textos básicos de teste, equivalentes aos domínios Core e Auth do Confirmai.</summary>
internal sealed class BasicTexts : IUiTextProvider
{
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> GetAllTexts()
        => new FakeUiTextProvider()
            .Add("pt-BR", "Nav.Home", "Inicio")
            .Add("pt-BR", "Common.Loading", "Carregando...")
            .Add("pt-BR", "Common.Cancel", "Cancelar")
            .Add("pt-BR", "Greeting.Format", "Ola, {0}!")
            .Add("pt-BR", "App.NotAuthorized", "Voce nao tem permissao para acessar esta pagina.")
            .Add("pt-BR", "Only.Portuguese", "So existe em portugues")
            .Add("en-US", "Nav.Home", "Home")
            .Add("en-US", "Common.Loading", "Loading...")
            .Add("en-US", "Common.Cancel", "Cancel")
            .Add("en-US", "Greeting.Format", "Hello, {0}!")
            .Add("en-US", "App.NotAuthorized", "You are not authorized to access this page.")
            .Add("es-ES", "Nav.Home", "Inicio")
            .Add("es-ES", "Common.Loading", "Cargando...")
            .Add("es-ES", "App.NotAuthorized", "No tienes permiso para acceder a esta pagina.")
            .GetAllTexts();
}

/// <summary>Segundo provedor, com chaves próprias (domínio de outro pacote ou app).</summary>
internal sealed class AdminTexts : IUiTextProvider
{
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> GetAllTexts()
        => new FakeUiTextProvider()
            .Add("pt-BR", "Admin.Nav.Users", "Usuarios")
            .Add("pt-BR", "AdminDashboard.Title", "Painel Administrativo")
            .Add("en-US", "Admin.Nav.Users", "Users")
            .Add("en-US", "AdminDashboard.Title", "Admin Dashboard")
            .GetAllTexts();
}

/// <summary>Repete uma chave de <see cref="BasicTexts"/> só para provocar o erro de duplicata.</summary>
internal sealed class ConflictingTexts : IUiTextProvider
{
    public IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> GetAllTexts()
        => new FakeUiTextProvider()
            .Add("pt-BR", "common.loading", "Outro texto")
            .GetAllTexts();
}

internal static class TestHost
{
    public static readonly string[] AllLanguages = ["pt-BR", "en-US", "es-ES"];

    public static LanguagePreferenceService NewLanguage(string? selected = null)
    {
        var service = new LanguagePreferenceService(AllLanguages);
        if (selected is not null)
        {
            service.SetLanguage(selected);
        }

        return service;
    }

    public static UiTextService NewUi(string? selected = null, params IUiTextProvider[] providers)
    {
        var language = NewLanguage(selected);
        var catalog = UiTextCatalog.Build(providers.Length == 0 ? [new BasicTexts(), new AdminTexts()] : providers, AllLanguages);
        return new UiTextService(language, catalog);
    }

    /// <summary>Monta um host mínimo, com a configuração em memória, sem iniciá-lo.</summary>
    public static IHost BuildHost(
        IEnumerable<KeyValuePair<string, string?>>? config = null,
        Action<IServiceCollection>? configure = null)
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Configuration.AddInMemoryCollection(config ?? []);
        builder.Services.AddPlataformaCore(builder.Configuration);
        configure?.Invoke(builder.Services);
        return builder.Build();
    }
}
