using Microsoft.EntityFrameworkCore;

namespace Plataforma.Data.Services;

internal sealed class DbContextFactoryAdapter<TContext>(IDbContextFactory<TContext> factory) : IPlataformaDbContextFactory
    where TContext : DbContext, IPlataformaDbContext
{
    public async Task<IPlataformaDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default)
        => await factory.CreateDbContextAsync(cancellationToken);
}
