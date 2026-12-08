using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Plataforma.Data.Auditing;
using Plataforma.Data.Models;
using Plataforma.Data.Services;
using Sample.Web.Data;

namespace Sample.Web.Tests;

public sealed class SampleDataIntegrationTests(SampleDataWebAppFactory factory) : IClassFixture<SampleDataWebAppFactory>
{
    [Fact]
    public async Task Sample_AppliesMigration_AndPersistsAuditInIsolatedSchema()
    {
        using var scope = factory.Services.CreateScope();
        var logService = scope.ServiceProvider.GetRequiredService<LogService>();

        await logService.AuditAsync(
            AuditEvents.UserRegistered,
            AuditEntities.User,
            "integration-user",
            "integration audit",
            actorUserId: null,
            metadata: new { Test = true },
            ct: TestContext.Current.CancellationToken);

        var dbFactory = scope.ServiceProvider.GetRequiredService<Microsoft.EntityFrameworkCore.IDbContextFactory<SampleDbContext>>();
        await using var db = await dbFactory.CreateDbContextAsync(TestContext.Current.CancellationToken);
        var saved = await db.Logs.SingleAsync(l => l.Message == "integration audit", TestContext.Current.CancellationToken);
        Assert.Equal("integration audit", saved.Message);
        Assert.Equal(AuditEvents.UserRegistered, saved.EventType);

        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = new NpgsqlCommand(
            "SELECT table_name FROM information_schema.tables WHERE table_schema = current_schema() AND table_type = 'BASE TABLE' ORDER BY table_name",
            connection);
        await using var reader = await command.ExecuteReaderAsync(TestContext.Current.CancellationToken);
        var tables = new List<string>();
        while (await reader.ReadAsync(TestContext.Current.CancellationToken))
        {
            tables.Add(reader.GetString(0));
        }

        Assert.Equal(
            ["AppSettings", "AspNetRoleClaims", "AspNetRoles", "AspNetUserClaims", "AspNetUserLogins", "AspNetUserRoles", "AspNetUserTokens", "AspNetUsers", "DataProtectionKeys", "Logs", "__EFMigrationsHistory"],
            tables);
    }
    [Fact]
    public async Task Sample_RetentionAnonymizesAndPurgesLogsInPostgres()
    {
        using var scope = factory.Services.CreateScope();
        var dbFactory = scope.ServiceProvider.GetRequiredService<Microsoft.EntityFrameworkCore.IDbContextFactory<SampleDbContext>>();
        await using (var db = await dbFactory.CreateDbContextAsync(TestContext.Current.CancellationToken))
        {
            db.Logs.AddRange(
                new AppLog { Timestamp = DateTime.UtcNow.AddDays(-31), IpAddress = "192.0.2.10", EventType = "user.login", Message = "retention-anonymize" },
                new AppLog { Timestamp = DateTime.UtcNow.AddDays(-91), EventType = "user.login", Message = "retention-purge" },
                new AppLog { Timestamp = DateTime.UtcNow.AddDays(-91), EventType = "payment.confirmed", Message = "retention-keep" });
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var retention = scope.ServiceProvider.GetRequiredService<LogRetentionService>();
        await retention.RunOnceAsync(TestContext.Current.CancellationToken);

        await using var verify = await dbFactory.CreateDbContextAsync(TestContext.Current.CancellationToken);
        Assert.Null((await verify.Logs.SingleAsync(l => l.Message == "retention-anonymize", TestContext.Current.CancellationToken)).IpAddress);
        Assert.False(await verify.Logs.AnyAsync(l => l.Message == "retention-purge", TestContext.Current.CancellationToken));
        Assert.True(await verify.Logs.AnyAsync(l => l.Message == "retention-keep", TestContext.Current.CancellationToken));
    }
}
