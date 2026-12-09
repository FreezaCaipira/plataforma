using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Plataforma.Data.Tests;

public class DataRegistrationTests
{
    [Fact]
    public void AddPlataformaData_RegistersFactoryAdapterAndServices()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContextFactory<TestDbContext>(options => options.UseSqlite(connection));
        services.AddPlataformaData<TestDbContext, PlataformaUser>(new ConfigurationBuilder().Build());
        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<IPlataformaDbContextFactory>());
        Assert.NotNull(provider.GetRequiredService<LogService>());
        Assert.NotNull(provider.GetRequiredService<LogRetentionService>());
        Assert.IsType<NullAuditContextAccessor>(provider.GetRequiredService<IAuditContextAccessor>());
    }

    [Fact]
    public void AddPlataformaData_ChamadoDuasVezes_RegistraUmWorkerDeRetencao()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContextFactory<TestDbContext>(options => options.UseSqlite(connection));
        var configuration = new ConfigurationBuilder().Build();

        services.AddPlataformaData<TestDbContext, PlataformaUser>(configuration);
        services.AddPlataformaData<TestDbContext, PlataformaUser>(configuration);
        using var provider = services.BuildServiceProvider();

        var workers = provider.GetServices<IHostedService>().OfType<LogRetentionService>().ToList();
        Assert.Single(workers);
    }

    [Fact]
    public void AddPlataformaData_ComValidateScopes_ResolveAFactory()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        var services = new ServiceCollection();
        services.AddLogging();
        // Padrão do AddDbContextFactory: singleton. O adaptador do Data exige isso (DT-006).
        services.AddDbContextFactory<TestDbContext>(options => options.UseSqlite(connection));
        services.AddPlataformaData<TestDbContext, PlataformaUser>(new ConfigurationBuilder().Build());

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions
        {
            ValidateScopes = true,
            ValidateOnBuild = true,
        });
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IPlataformaDbContextFactory>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<LogService>());
    }
}
