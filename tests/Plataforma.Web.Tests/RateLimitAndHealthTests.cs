namespace Plataforma.Web.Tests;

public class RateLimitAndHealthTests
{
    [Fact]
    public async Task RateLimit_Auth_DevolveHttp429AposOLimite()
    {
        var config = new Dictionary<string, string?> { ["Plataforma:Web:RateLimit:Auth:PermitLimit"] = "2" };
        await using var host = await TestWebHost.CreateAsync(
            config: config,
            map: app => app.MapGet("/auth-ping", () => "ok").RequireRateLimiting(PlataformaRateLimitPolicies.Auth));

        using var first = await host.Client.GetAsync("/auth-ping", TestContext.Current.CancellationToken);
        using var second = await host.Client.GetAsync("/auth-ping", TestContext.Current.CancellationToken);
        using var third = await host.Client.GetAsync("/auth-ping", TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.TooManyRequests, third.StatusCode);
    }

    [Fact]
    public async Task Health_Devolve200()
    {
        await using var host = await TestWebHost.CreateAsync();

        using var response = await host.Client.GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
    }
}
