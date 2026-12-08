using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Plataforma.Core.Tests;

public class CoreRegistrationTests
{
    private static KeyValuePair<string, string?>[] Languages(params string[] codes)
        => codes.Select((code, i) => new KeyValuePair<string, string?>($"Plataforma:Languages:{i}", code)).ToArray();

    [Fact]
    public async Task Boot_WithoutLanguagesConfig_EnablesOnlyPtBr()
    {
        using var host = TestHost.BuildHost(configure: s => s.AddUiTexts<BasicTexts>());
        await host.StartAsync(TestContext.Current.CancellationToken);

        using var scope = host.Services.CreateScope();
        var language = scope.ServiceProvider.GetRequiredService<LanguagePreferenceService>();
        language.SetLanguage("en-US");

        Assert.Equal("pt-BR", language.SelectedLanguage);
        Assert.Equal(["pt-BR"], language.SupportedLanguages.Select(l => l.Code));
    }

    [Fact]
    public async Task Boot_WithLanguagesConfig_EnablesThem_AndResolvesTheTextService()
    {
        using var host = TestHost.BuildHost(Languages("pt-BR", "en-US"), s => s.AddUiTexts<BasicTexts>());
        await host.StartAsync(TestContext.Current.CancellationToken);

        using var scope = host.Services.CreateScope();
        var language = scope.ServiceProvider.GetRequiredService<LanguagePreferenceService>();
        var ui = scope.ServiceProvider.GetRequiredService<UiTextService>();

        language.SetLanguage("en-US");
        Assert.Equal("Home", ui["Nav.Home"]);
        language.SetLanguage("es-ES"); // desligado: volta para pt-BR
        Assert.Equal("Inicio", ui["Nav.Home"]);
    }

    [Fact]
    public async Task Boot_MergesTextsFromNProviders()
    {
        using var host = TestHost.BuildHost(
            Languages("pt-BR", "en-US"),
            s => s.AddUiTexts<BasicTexts>().AddUiTexts<AdminTexts>());
        await host.StartAsync(TestContext.Current.CancellationToken);

        var catalog = host.Services.GetRequiredService<UiTextCatalog>();

        Assert.True(catalog.TryGetText("en-US", "Admin.Nav.Users", out var text));
        Assert.Equal("Users", text);
    }

    [Fact]
    public async Task AddUiTexts_CalledBeforeAddPlataformaCore_AlsoWorks()
    {
        var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings());
        builder.Services.AddUiTexts<BasicTexts>();
        builder.Services.AddPlataformaCore(builder.Configuration);
        using var host = builder.Build();

        await host.StartAsync(TestContext.Current.CancellationToken);

        Assert.True(host.Services.GetRequiredService<UiTextCatalog>().TryGetText("pt-BR", "Nav.Home", out _));
    }

    [Fact]
    public async Task AddUiTexts_SameProviderTwice_IsRegisteredOnce()
    {
        using var host = TestHost.BuildHost(configure: s => s.AddUiTexts<BasicTexts>().AddUiTexts<BasicTexts>());

        await host.StartAsync(TestContext.Current.CancellationToken);

        Assert.Single(host.Services.GetServices<IUiTextProvider>());
    }

    [Fact]
    public async Task Boot_DuplicateKeyAcrossProviders_FailsTheHost()
    {
        using var host = TestHost.BuildHost(
            configure: s => s.AddUiTexts<BasicTexts>().AddUiTexts<ConflictingTexts>());

        var ex = await Assert.ThrowsAsync<UiTextCatalogException>(() => host.StartAsync(TestContext.Current.CancellationToken));

        Assert.Contains("common.loading", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Catalog_IsSingleton_AndServicesAreScoped()
    {
        using var host = TestHost.BuildHost(configure: s => s.AddUiTexts<BasicTexts>());

        using var scopeA = host.Services.CreateScope();
        using var scopeB = host.Services.CreateScope();

        Assert.Same(
            scopeA.ServiceProvider.GetRequiredService<UiTextCatalog>(),
            scopeB.ServiceProvider.GetRequiredService<UiTextCatalog>());
        Assert.NotSame(
            scopeA.ServiceProvider.GetRequiredService<LanguagePreferenceService>(),
            scopeB.ServiceProvider.GetRequiredService<LanguagePreferenceService>());
        Assert.NotSame(
            scopeA.ServiceProvider.GetRequiredService<UiTextService>(),
            scopeB.ServiceProvider.GetRequiredService<UiTextService>());
    }

    // ---- Validação de Plataforma:Languages (derruba o boot, com mensagem clara) ---------------------------------

    [Fact]
    public async Task Boot_LanguagesWithoutPtBr_FailsTheHost()
    {
        using var host = TestHost.BuildHost(Languages("en-US"));

        var ex = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync(TestContext.Current.CancellationToken));

        Assert.Contains("pt-BR", ex.Message, StringComparison.Ordinal);
        Assert.Contains("Plataforma:Languages", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Boot_DuplicateLanguages_FailsTheHost()
    {
        using var host = TestHost.BuildHost(Languages("pt-BR", "en-US", "EN-us"));

        var ex = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync(TestContext.Current.CancellationToken));

        Assert.Contains("en-US", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("xx-INVALID-CODE")]
    [InlineData("not a culture")]
    [InlineData("")]
    public async Task Boot_InvalidLanguageCode_FailsTheHost(string code)
    {
        using var host = TestHost.BuildHost(Languages("pt-BR", code));

        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Boot_LanguageCodesAreNormalized()
    {
        using var host = TestHost.BuildHost(Languages("PT-br", "en-us"), s => s.AddUiTexts<BasicTexts>());
        await host.StartAsync(TestContext.Current.CancellationToken);

        using var scope = host.Services.CreateScope();
        var language = scope.ServiceProvider.GetRequiredService<LanguagePreferenceService>();

        Assert.Equal(["pt-BR", "en-US"], language.SupportedLanguages.Select(l => l.Code));
    }
}
