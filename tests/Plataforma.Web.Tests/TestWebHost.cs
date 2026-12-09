using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Plataforma.Web;

namespace Plataforma.Web.Tests;

/// <summary>
/// Host mínimo de teste (DQ-025, opção B). Usa <c>WebApplication</c> com <c>UseTestServer</c>, sem
/// <c>WebApplicationFactory</c>, porque o projeto de testes já tem o <c>Main</c> do Microsoft.Testing.Platform.
/// </summary>
internal sealed class TestWebHost : IAsyncDisposable
{
    private readonly WebApplication _app;

    private TestWebHost(WebApplication app, HttpClient client)
    {
        _app = app;
        Client = client;
    }

    /// <summary>Cliente HTTP do TestServer, com base <c>https://localhost</c>.</summary>
    public HttpClient Client { get; }

    /// <summary>Provedor de serviços do host.</summary>
    public IServiceProvider Services => _app.Services;

    /// <summary>
    /// Monta e inicia o host. <paramref name="config"/> sobrescreve a configuração; <c>ServiceName</c> vem como
    /// <c>test</c> salvo se o teste informar outro valor. <paramref name="beforeWeb"/> e <paramref name="afterWeb"/>
    /// permitem registrar outros pacotes antes ou depois de <c>AddPlataformaWeb</c>.
    /// </summary>
    public static async Task<TestWebHost> CreateAsync(
        string environment = "Production",
        IDictionary<string, string?>? config = null,
        Action<WebApplication>? map = null,
        Action<WebApplicationBuilder>? beforeWeb = null,
        Action<WebApplicationBuilder>? afterWeb = null,
        IPAddress? remoteAddress = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();

        var settings = new Dictionary<string, string?> { ["Plataforma:Web:ServiceName"] = "test" };
        if (config is not null)
        {
            foreach (var pair in config)
            {
                settings[pair.Key] = pair.Value;
            }
        }

        builder.Configuration.AddInMemoryCollection(settings);

        beforeWeb?.Invoke(builder);
        builder.AddPlataformaWeb();
        afterWeb?.Invoke(builder);

        var app = builder.Build();
        if (remoteAddress is not null)
        {
            // O TestServer usa loopback. O ASP.NET confia em loopback por padrão, então um IP público simula um cliente sem confiança.
            app.Use(async (context, next) =>
            {
                context.Connection.RemoteIpAddress = remoteAddress;
                await next(context);
            });
        }

        app.UsePlataformaWeb();
        map?.Invoke(app);
        app.MapGet("/ping", () => "ok");

        try
        {
            await app.StartAsync();
        }
        catch
        {
            await app.DisposeAsync();
            throw;
        }

        var client = app.GetTestClient();
        client.BaseAddress = new Uri("https://localhost");
        return new TestWebHost(app, client);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await _app.StopAsync();
        await _app.DisposeAsync();
    }
}
