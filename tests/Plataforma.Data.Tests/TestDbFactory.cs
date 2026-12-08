using Microsoft.EntityFrameworkCore;

namespace Plataforma.Data.Tests;

internal static class TestDbFactory
{
    public static IDbContextFactory<TestDbContext> Create()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase($"data-tests-{Guid.NewGuid():N}")
            .Options;
        return new PooledTestFactory(options);
    }

    private sealed class PooledTestFactory(DbContextOptions<TestDbContext> options) : IDbContextFactory<TestDbContext>
    {
        public TestDbContext CreateDbContext() => new(options);
        public Task<TestDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
            => Task.FromResult(new TestDbContext(options));
    }
}

internal sealed class TestDbContext(DbContextOptions<TestDbContext> options)
    : PlataformaDbContext<PlataformaUser>(options);

internal sealed class FakeAuditContextAccessor(string? ipAddress, string? correlationId) : IAuditContextAccessor
{
    public string? IpAddress { get; } = ipAddress;
    public string? CorrelationId { get; } = correlationId;
}
