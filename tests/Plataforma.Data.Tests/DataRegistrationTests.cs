using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Plataforma.Data.Tests;

public class DataRegistrationTests
{
    [Fact]
    public void AddPlataformaData_RegistersFactoryAdapterAndServices()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContextFactory<TestDbContext>(options => options.UseInMemoryDatabase("registration"));
        services.AddPlataformaData<TestDbContext, PlataformaUser>(new ConfigurationBuilder().Build());
        using var provider = services.BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<IPlataformaDbContextFactory>());
        Assert.NotNull(provider.GetRequiredService<LogService>());
        Assert.NotNull(provider.GetRequiredService<LogRetentionService>());
        Assert.IsType<NullAuditContextAccessor>(provider.GetRequiredService<IAuditContextAccessor>());
    }
}
