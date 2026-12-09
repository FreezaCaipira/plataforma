namespace Plataforma.Web.Tests;

public class HeadersAndCspTests
{
    private static string Csp(HttpResponseMessage response)
        => response.Headers.GetValues("Content-Security-Policy").Single();

    [Fact]
    public async Task Headers_ResponseTemOsQuatroHeadersDeSeguranca()
    {
        await using var host = await TestWebHost.CreateAsync();

        using var response = await host.Client.GetAsync("/ping", TestContext.Current.CancellationToken);

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("strict-origin-when-cross-origin", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Equal("camera=(), microphone=(), geolocation=()", response.Headers.GetValues("Permissions-Policy").Single());
    }

    [Fact]
    public async Task Csp_TemNonceDiferenteACadaRequisicao()
    {
        await using var host = await TestWebHost.CreateAsync();

        using var first = await host.Client.GetAsync("/ping", TestContext.Current.CancellationToken);
        using var second = await host.Client.GetAsync("/ping", TestContext.Current.CancellationToken);

        Assert.Contains("'nonce-", Csp(first), StringComparison.Ordinal);
        Assert.NotEqual(Csp(first), Csp(second));
    }

    [Fact]
    public async Task Csp_NonceDoHeaderIgualAoDeGetCspNonce()
    {
        await using var host = await TestWebHost.CreateAsync(map: app =>
            app.MapGet("/nonce", (HttpContext context) => context.GetCspNonce() ?? string.Empty));

        using var response = await host.Client.GetAsync("/nonce", TestContext.Current.CancellationToken);
        var nonce = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.False(string.IsNullOrEmpty(nonce));
        Assert.Contains($"'nonce-{nonce}'", Csp(response), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Csp_IncluiOrigensConfiguradas()
    {
        var config = new Dictionary<string, string?>
        {
            ["Plataforma:Web:Csp:ScriptSources:0"] = "https://cdn.exemplo.com",
            ["Plataforma:Web:Csp:StyleSources:0"] = "https://estilos.exemplo.com",
            ["Plataforma:Web:Csp:FontSources:0"] = "https://fontes.exemplo.com",
            ["Plataforma:Web:Csp:ImgSources:0"] = "https://imagens.exemplo.com",
            ["Plataforma:Web:Csp:ConnectSources:0"] = "https://api.exemplo.com",
            ["Plataforma:Web:Csp:FormActions:0"] = "https://pagamento.exemplo.com",
        };
        await using var host = await TestWebHost.CreateAsync(config: config);

        using var response = await host.Client.GetAsync("/ping", TestContext.Current.CancellationToken);
        var csp = Csp(response);

        Assert.Contains("https://cdn.exemplo.com", csp, StringComparison.Ordinal);
        Assert.Contains("https://estilos.exemplo.com", csp, StringComparison.Ordinal);
        Assert.Contains("https://fontes.exemplo.com", csp, StringComparison.Ordinal);
        Assert.Contains("https://imagens.exemplo.com", csp, StringComparison.Ordinal);
        Assert.Contains("https://api.exemplo.com", csp, StringComparison.Ordinal);
        Assert.Contains("https://pagamento.exemplo.com", csp, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Csp_SemConfiguracao_NaoTemOrigemExterna()
    {
        await using var host = await TestWebHost.CreateAsync();

        using var response = await host.Client.GetAsync("/ping", TestContext.Current.CancellationToken);

        Assert.DoesNotContain("https://", Csp(response), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Csp_WsSoEmDevelopment()
    {
        await using var development = await TestWebHost.CreateAsync(environment: "Development");
        await using var production = await TestWebHost.CreateAsync(environment: "Production");

        using var devResponse = await development.Client.GetAsync("/ping", TestContext.Current.CancellationToken);
        using var prodResponse = await production.Client.GetAsync("/ping", TestContext.Current.CancellationToken);

        Assert.Contains(" ws:", Csp(devResponse), StringComparison.Ordinal);
        Assert.DoesNotContain(" ws:", Csp(prodResponse), StringComparison.Ordinal);
    }
}
