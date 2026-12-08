using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Plataforma.Data;
using Plataforma.Data.Auditing;
using Plataforma.Data.Configuration;
using Plataforma.Data.Models;
using Plataforma.Data.Services;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Registro do pacote <c>Plataforma.Data</c>.</summary>
public static class PlataformaDataServiceCollectionExtensions
{
    /// <summary>
    /// Registra o adaptador de contexto, auditoria e retenção. O app registra antes o seu
    /// <c>IDbContextFactory&lt;TContext&gt;</c>, com a connection string e o provider que escolher.
    /// </summary>
    /// <typeparam name="TContext">Contexto do app, derivado de <see cref="PlataformaDbContext{TUser}"/>.</typeparam>
    /// <typeparam name="TUser">Usuário do app.</typeparam>
    /// <param name="services">Coleção de serviços.</param>
    /// <param name="configuration">Configuração, usada em <c>Plataforma:Data:LogRetention</c>.</param>
    /// <returns>A mesma coleção para encadeamento.</returns>
    public static IServiceCollection AddPlataformaData<TContext, TUser>(
        this IServiceCollection services,
        IConfiguration configuration)
        where TContext : PlataformaDbContext<TUser>
        where TUser : PlataformaUser
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.TryAddSingleton<IPlataformaDbContextFactory, DbContextFactoryAdapter<TContext>>();
        services.TryAddSingleton<IAuditContextAccessor, NullAuditContextAccessor>();

        services.AddOptions<LogRetentionOptions>()
            .Bind(configuration.GetSection(LogRetentionOptions.SectionName))
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<LogRetentionOptions>, LogRetentionOptionsValidator>());

        services.TryAddScoped<LogService>();
        services.TryAddSingleton<LogRetentionService>();
        services.AddSingleton<IHostedService>(sp => sp.GetRequiredService<LogRetentionService>());

        return services;
    }
}
