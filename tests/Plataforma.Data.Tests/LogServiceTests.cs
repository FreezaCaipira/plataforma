using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Plataforma.Data.Tests;

public class LogServiceTests
{
    [Fact]
    public async Task LogAsync_PersistsLegacyFields()
    {
        var factory = TestDbFactory.Create();
        var service = new LogService(factory, NullLogger<LogService>.Instance);

        await service.LogAsync("payment started", "Payment", "Warning", "user-42", ct: TestContext.Current.CancellationToken);

        await using var db = await factory.CreateDbContextAsync(TestContext.Current.CancellationToken);
        var saved = Assert.Single(db.Logs);
        Assert.Equal("payment started", saved.Message);
        Assert.Equal("Payment", saved.Source);
        Assert.Equal("Warning", saved.Level);
        Assert.Equal("user-42", saved.UserId);
        Assert.Null(saved.Exception);
    }

    [Fact]
    public async Task LogAsync_PersistsExceptionText()
    {
        var factory = TestDbFactory.Create();
        var service = new LogService(factory, NullLogger<LogService>.Instance);

        await service.LogAsync("failed", ex: new InvalidOperationException("boom"), ct: TestContext.Current.CancellationToken);

        await using var db = await factory.CreateDbContextAsync(TestContext.Current.CancellationToken);
        var saved = Assert.Single(db.Logs);
        Assert.Contains("InvalidOperationException", saved.Exception, StringComparison.Ordinal);
        Assert.Contains("boom", saved.Exception, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AuditAsync_PersistsStructuredFieldsAndMasksEmail()
    {
        var factory = TestDbFactory.Create();
        var service = new LogService(factory, NullLogger<LogService>.Instance);

        await service.AuditAsync(
            AuditEvents.UserLoginSuccess,
            AuditEntities.User,
            "user-7",
            "User logged in",
            actorUserId: "user-7",
            metadata: new { Email = "john.doe@example.com", Attempt = 1 },
            ct: TestContext.Current.CancellationToken);

        await using var db = await factory.CreateDbContextAsync(TestContext.Current.CancellationToken);
        var saved = Assert.Single(db.Logs);
        Assert.Equal(AuditEvents.UserLoginSuccess, saved.EventType);
        Assert.Equal(AuditEntities.User, saved.EntityType);
        Assert.Equal("user-7", saved.EntityId);
        Assert.Equal("user-7", saved.UserId);
        Assert.Contains("j***@example.com", saved.MetadataJson, StringComparison.Ordinal);
        Assert.DoesNotContain("john.doe@example.com", saved.MetadataJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AuditAsync_UsesAuditContextAndCallsSinksAfterPersistence()
    {
        var factory = TestDbFactory.Create();
        var sink = new RecordingAuditSink();
        var context = new FakeAuditContextAccessor("12345678901234567890123456789012345678901234567890123456789012345", new string('c', 90));
        var service = new LogService(factory, NullLogger<LogService>.Instance, context, [sink]);

        await service.AuditAsync(AuditEvents.SettingsChanged, AuditEntities.Setting, "site", "changed", ct: TestContext.Current.CancellationToken);

        await using var db = await factory.CreateDbContextAsync(TestContext.Current.CancellationToken);
        var saved = Assert.Single(db.Logs);
        Assert.Equal(64, saved.IpAddress?.Length);
        Assert.Equal(80, saved.CorrelationId?.Length);
        Assert.Equal(saved.EventType, sink.Log?.EventType);
        Assert.Equal(saved.EntityId, sink.Log?.EntityId);
    }

    [Fact]
    public async Task AuditAsync_SinkFailureDoesNotPreventPersistence()
    {
        var factory = TestDbFactory.Create();
        var service = new LogService(factory, NullLogger<LogService>.Instance, sinks: [new ThrowingAuditSink()]);

        await service.AuditAsync(AuditEvents.SettingsChanged, AuditEntities.Setting, "site", "changed", ct: TestContext.Current.CancellationToken);

        await using var db = await factory.CreateDbContextAsync(TestContext.Current.CancellationToken);
        Assert.Single(db.Logs);
    }

    [Fact]
    public async Task AuditAsync_MetadataQueNaoSerializa_GravaComMetadataNulaEEmiteWarning()
    {
        var factory = TestDbFactory.Create();
        var logger = new CapturingLogger<LogService>();
        var service = new LogService(factory, logger);

        await service.AuditAsync(
            AuditEvents.UserLoginSuccess,
            AuditEntities.User,
            "user-7",
            "com metadata ciclica",
            metadata: new CycleNode(),
            ct: TestContext.Current.CancellationToken);

        await using var db = await factory.CreateDbContextAsync(TestContext.Current.CancellationToken);
        var saved = await db.Logs.SingleAsync(l => l.Message == "com metadata ciclica", TestContext.Current.CancellationToken);
        Assert.Null(saved.MetadataJson);
        Assert.Equal(AuditEvents.UserLoginSuccess, saved.EventType);

        var warning = Assert.Single(logger.Entries, e => e.Level == LogLevel.Warning);
        Assert.Contains(nameof(CycleNode), warning.Message, StringComparison.Ordinal);
    }

    private sealed class CycleNode
    {
        public CycleNode? Next { get; set; }

        public CycleNode()
        {
            Next = this;
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task AuditAsync_RejectsBlankEventType(string eventType)
    {
        var service = new LogService(TestDbFactory.Create(), NullLogger<LogService>.Instance);

        await Assert.ThrowsAsync<ArgumentException>(() => service.AuditAsync(eventType, AuditEntities.User, "1", "message", ct: TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AuditAsync_RejectsOversizedEntityType()
    {
        var service = new LogService(TestDbFactory.Create(), NullLogger<LogService>.Instance);

        await Assert.ThrowsAsync<ArgumentException>(() => service.AuditAsync(AuditEvents.UserRegistered, new string('x', 41), "1", "message", ct: TestContext.Current.CancellationToken));
    }

    private sealed class RecordingAuditSink : IAuditSink
    {
        public AppLog? Log { get; private set; }
        public Task HandleAsync(AppLog log, CancellationToken ct) { Log = log; return Task.CompletedTask; }
    }

    private sealed class ThrowingAuditSink : IAuditSink
    {
        public Task HandleAsync(AppLog log, CancellationToken ct) => throw new InvalidOperationException("sink failed");
    }
}
