using Microsoft.AspNetCore.Mvc.Testing;

namespace Sample.Web.Tests;

/// <summary>Aceite da Task 2: o sample mostra o mesmo texto em pt-BR e en-US.</summary>
public class SampleI18nTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private async Task<string> GetHtmlAsync(string url)
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(url, TestContext.Current.CancellationToken);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Home_WithoutLang_ShowsPortuguese()
    {
        var html = await GetHtmlAsync("/");

        Assert.Contains("Este texto vem do Plataforma.Core.", html, StringComparison.Ordinal);
        Assert.Contains("<html lang=\"pt-BR\">", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Home_WithLangEnUs_ShowsEnglish()
    {
        var html = await GetHtmlAsync("/?lang=en-US");

        Assert.Contains("This text comes from Plataforma.Core.", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Este texto vem do Plataforma.Core.", html, StringComparison.Ordinal);
        Assert.Contains("<html lang=\"en-US\">", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Home_WithLangInLowercase_ShowsEnglish()
    {
        var html = await GetHtmlAsync("/?lang=en-us");

        Assert.Contains("This text comes from Plataforma.Core.", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Home_WithDisabledLanguage_FallsBackToPortuguese()
    {
        // es-ES não está em Plataforma:Languages do sample.
        var html = await GetHtmlAsync("/?lang=es-ES");

        Assert.Contains("Este texto vem do Plataforma.Core.", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Home_TitleFollowsLanguage()
    {
        Assert.Contains("<title>Plataforma: exemplo</title>", await GetHtmlAsync("/"), StringComparison.Ordinal);
        Assert.Contains("<title>Platform: sample</title>", await GetHtmlAsync("/?lang=en-US"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Home_ListsOnlyTheEnabledLanguages()
    {
        var html = await GetHtmlAsync("/");

        Assert.Contains("hreflang=\"pt-BR\"", html, StringComparison.Ordinal);
        Assert.Contains("hreflang=\"en-US\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("hreflang=\"es-ES\"", html, StringComparison.Ordinal);
    }
}
