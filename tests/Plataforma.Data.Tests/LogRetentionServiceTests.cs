using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Plataforma.Data.Tests;

public class LogRetentionServiceTests
{
    [Fact]
    public async Task RunOnce_AnonymizesOldIpsAndPurgesOldOperationalLogs()
    {
        var factory = TestDbFactory.Create();
        await using (var db = await factory.CreateDbContextAsync(TestContext.Current.CancellationToken))
        {
            db.Logs.AddRange(
                new AppLog { Timestamp = DateTime.UtcNow.AddDays(-31), IpAddress = "1.2.3.4", EventType = "user.login", Message = "anonymize" },
                new AppLog { Timestamp = DateTime.UtcNow.AddDays(-91), EventType = "user.login", Message = "purge" },
                new AppLog { Timestamp = DateTime.UtcNow.AddDays(-200), EventType = "payment.confirmed", Message = "keep-payment" },
                new AppLog { Timestamp = DateTime.UtcNow.AddDays(-200), EventType = "order.created", Message = "keep-order" });
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var service = new LogRetentionService(factory, NullLogger<LogRetentionService>.Instance, Options.Create(new LogRetentionOptions()));
        await service.RunOnceAsync(TestContext.Current.CancellationToken);

        await using var verify = await factory.CreateDbContextAsync(TestContext.Current.CancellationToken);
        Assert.Null((await verify.Logs.SingleAsync(l => l.Message == "anonymize", TestContext.Current.CancellationToken)).IpAddress);
        Assert.False(await verify.Logs.AnyAsync(l => l.Message == "purge", TestContext.Current.CancellationToken));
        Assert.True(await verify.Logs.AnyAsync(l => l.Message == "keep-payment", TestContext.Current.CancellationToken));
        Assert.True(await verify.Logs.AnyAsync(l => l.Message == "keep-order", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RunOnce_UsesConfiguredPrefixesAndDays()
    {
        var factory = TestDbFactory.Create();
        await using (var db = await factory.CreateDbContextAsync(TestContext.Current.CancellationToken))
        {
            db.Logs.AddRange(
                new AppLog { Timestamp = DateTime.UtcNow.AddDays(-8), IpAddress = "10.0.0.1", EventType = "billing.invoice", Message = "keep-custom" },
                new AppLog { Timestamp = DateTime.UtcNow.AddDays(-8), EventType = "payment.confirmed", Message = "purge-default" });
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var options = Options.Create(new LogRetentionOptions { AnonymizeIpAfterDays = 7, PurgeAfterDays = 7, ProtectedEventPrefixes = ["billing."] });
        var service = new LogRetentionService(factory, NullLogger<LogRetentionService>.Instance, options);
        await service.RunOnceAsync(TestContext.Current.CancellationToken);

        await using var verify = await factory.CreateDbContextAsync(TestContext.Current.CancellationToken);
        Assert.True(await verify.Logs.AnyAsync(l => l.Message == "keep-custom", TestContext.Current.CancellationToken));
        Assert.False(await verify.Logs.AnyAsync(l => l.Message == "purge-default", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task RunOnce_DoesNotPurgeRecentOrAlreadyAnonymizedLogs()
    {
        var factory = TestDbFactory.Create();
        await using (var db = await factory.CreateDbContextAsync(TestContext.Current.CancellationToken))
        {
            db.Logs.AddRange(
                new AppLog { Timestamp = DateTime.UtcNow.AddDays(-10), IpAddress = "10.0.0.2", EventType = "user.login", Message = "recent" },
                new AppLog { Timestamp = DateTime.UtcNow.AddDays(-100), IpAddress = null, EventType = "user.login", Message = "null-ip" });
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        var service = new LogRetentionService(factory, NullLogger<LogRetentionService>.Instance, Options.Create(new LogRetentionOptions()));
        await service.RunOnceAsync(TestContext.Current.CancellationToken);

        await using var verify = await factory.CreateDbContextAsync(TestContext.Current.CancellationToken);
        Assert.Equal("10.0.0.2", (await verify.Logs.SingleAsync(l => l.Message == "recent", TestContext.Current.CancellationToken)).IpAddress);
        Assert.False(await verify.Logs.AnyAsync(l => l.Message == "null-ip", TestContext.Current.CancellationToken));
    }
}
