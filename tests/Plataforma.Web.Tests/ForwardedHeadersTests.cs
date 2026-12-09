namespace Plataforma.Web.Tests;

public class ForwardedHeadersTests
{
    private static Task<TestWebHost> CreateDevelopmentHostAsync(IDictionary<string, string?>? config = null)
        => TestWebHost.CreateAsync(
            environment: "Development",
            config: config,
            map: app => app.MapGet("/scheme", (HttpContext context) => context.Request.Scheme),
            remoteAddress: System.Net.IPAddress.Parse("203.0.113.7"));

    private static async Task<string> GetSchemeWithForwardedProtoAsync(TestWebHost host, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/scheme");
        request.Headers.Add("X-Forwarded-Proto", "https");
        using var response = await host.Client.SendAsync(request, ct);
        return await response.Content.ReadAsStringAsync(ct);
    }

    [Fact]
    public async Task ForwardedHeaders_SemTrustAll_IgnoraXForwardedProto()
    {
        await using var host = await CreateDevelopmentHostAsync();

        var scheme = await GetSchemeWithForwardedProtoAsync(host, TestContext.Current.CancellationToken);

        Assert.Equal("http", scheme);
    }

    [Fact]
    public async Task ForwardedHeaders_ComTrustAll_UsaXForwardedProto()
    {
        var config = new Dictionary<string, string?> { ["Plataforma:Web:ForwardedHeaders:TrustAllProxies"] = "true" };
        await using var host = await CreateDevelopmentHostAsync(config);

        var scheme = await GetSchemeWithForwardedProtoAsync(host, TestContext.Current.CancellationToken);

        Assert.Equal("https", scheme);
    }
}
