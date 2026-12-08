using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Plataforma.Data.Tests;

internal static class TestDbFactory
{
    public static TestFactory Create() => new();
}

internal sealed class TestFactory : IDbContextFactory<TestDbContext>, IPlataformaDbContextFactory, IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<TestDbContext> _options;

    public TestFactory()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<TestDbContext>()
            .UseSqlite(_connection)
            .Options;
        using var db = new TestDbContext(_options);
        db.Database.EnsureCreated();
        db.Users.AddRange(
            new PlataformaUser { Id = "user-42", UserName = "user-42@test.local", NormalizedUserName = "USER-42@TEST.LOCAL" },
            new PlataformaUser { Id = "user-7", UserName = "user-7@test.local", NormalizedUserName = "USER-7@TEST.LOCAL" });
        db.SaveChanges();
    }

    public TestDbContext CreateDbContext() => new(_options);

    public Task<TestDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(new TestDbContext(_options));

    async Task<IPlataformaDbContext> IPlataformaDbContextFactory.CreateDbContextAsync(CancellationToken cancellationToken)
        => await CreateDbContextAsync(cancellationToken);

    public void Dispose() => _connection.Dispose();
}

internal sealed class TestDbContext(DbContextOptions<TestDbContext> options)
    : PlataformaDbContext<PlataformaUser>(options);

internal sealed class FakeAuditContextAccessor(string? ipAddress, string? correlationId) : IAuditContextAccessor
{
    public string? IpAddress { get; } = ipAddress;
    public string? CorrelationId { get; } = correlationId;
}
