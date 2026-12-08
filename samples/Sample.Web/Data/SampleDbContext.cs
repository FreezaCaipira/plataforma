using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Plataforma.Data;
using Plataforma.Data.Models;

namespace Sample.Web.Data;

/// <summary>Contexto do sample: apenas as entidades compartilhadas do Data.</summary>
public sealed class SampleDbContext(DbContextOptions<SampleDbContext> options)
    : PlataformaDbContext<PlataformaUser>(options);

/// <summary>Factory usada pelo EF CLI para criar a migration do sample.</summary>
public sealed class SampleDbContextFactory : IDesignTimeDbContextFactory<SampleDbContext>
{
    /// <inheritdoc />
    public SampleDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<SampleDbContext>()
            .UseNpgsql("Host=localhost;Database=sample;Username=sample;Password=sample")
            .Options;
        return new SampleDbContext(options);
    }
}
