using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Plataforma.Data;
using Plataforma.Data.Auditing;
using Plataforma.Data.Models;

namespace Plataforma.Web.Tests;

public class AuditContextAndOtelTests
{
    private static void RegisterData(WebApplicationBuilder builder, SqliteConnection connection)
    {
        builder.Services.AddDbContextFactory<WebTestDbContext>(options => options.UseSqlite(connection));
        builder.Services.AddPlataformaData<WebTestDbContext, PlataformaUser>(builder.Configuration);
    }

    [Fact]
    public async Task AuditContext_RegistradoAntesOuDepoisDoData_UsaOHttp()
    {
        // Ordem 1: Data antes do Web. Ordem 2: Data depois do Web. Nas duas, o accessor tem de ser o HTTP.
        using var connectionBefore = new SqliteConnection("Data Source=:memory:");
        using var connectionAfter = new SqliteConnection("Data Source=:memory:");
        Action<WebApplication> map = app => app.MapGet("/accessor", (IAuditContextAccessor accessor) => accessor.GetType().Name);

        await using (var before = await TestWebHost.CreateAsync(
            beforeWeb: builder => RegisterData(builder, connectionBefore),
            map: map))
        {
            using var response = await before.Client.GetAsync("/accessor", TestContext.Current.CancellationToken);
            Assert.Equal(nameof(HttpAuditContextAccessor), await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        }

        await using (var after = await TestWebHost.CreateAsync(
            afterWeb: builder => RegisterData(builder, connectionAfter),
            map: map))
        {
            using var response = await after.Client.GetAsync("/accessor", TestContext.Current.CancellationToken);
            Assert.Equal(nameof(HttpAuditContextAccessor), await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        }
    }

    [Fact]
    public async Task AuditContext_PreencheIpECorrelacaoDaRequisicao()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        await using var host = await TestWebHost.CreateAsync(
            afterWeb: builder => RegisterData(builder, connection),
            map: app =>
            {
                app.Use(async (context, next) =>
                {
                    context.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.7");
                    await next(context);
                });
                app.MapGet("/audit-context", (IAuditContextAccessor accessor) =>
                    $"{accessor.IpAddress}|{accessor.CorrelationId}");
            });

        using var response = await host.Client.GetAsync("/audit-context", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var parts = body.Split('|');

        Assert.Equal("203.0.113.7", parts[0]);
        Assert.False(string.IsNullOrWhiteSpace(parts[1]));
    }

    [Fact]
    public async Task Otel_SemEndpoint_NaoRegistraExportador()
    {
        await using var host = await TestWebHost.CreateAsync();

        Assert.Null(host.Services.GetService<TracerProvider>());
        Assert.Null(host.Services.GetService<MeterProvider>());
    }
}

internal sealed class WebTestDbContext(DbContextOptions<WebTestDbContext> options)
    : PlataformaDbContext<PlataformaUser>(options);
