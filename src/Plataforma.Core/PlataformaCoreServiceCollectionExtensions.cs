using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Plataforma.Core;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Registro do <c>Plataforma.Core</c> no contêiner de DI.</summary>
public static class PlataformaCoreServiceCollectionExtensions
{
    /// <summary>
    /// Registra o i18n do Core: opções (<c>Plataforma:Languages</c>, validadas no boot), o catálogo de textos
    /// (singleton), <see cref="LanguagePreferenceService"/> e <see cref="UiTextService"/> (scoped), e um validador
    /// que derruba o host se os provedores de texto forem inválidos. Configuração errada impede o boot.
    /// </summary>
    /// <param name="services">A coleção de serviços.</param>
    /// <param name="configuration">A configuração da aplicação. A seção lida é <c>Plataforma</c>.</param>
    /// <returns>A mesma coleção, para encadear chamadas.</returns>
    public static IServiceCollection AddPlataformaCore(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<PlataformaOptions>()
            .Bind(configuration.GetSection(PlataformaOptions.SectionName))
            .ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<PlataformaOptions>, PlataformaOptionsValidator>());

        // Ler IOptions<>.Value valida as opções e lança OptionsValidationException se estiverem erradas.
        services.TryAddSingleton(sp => EnabledLanguages.From(sp.GetRequiredService<IOptions<PlataformaOptions>>().Value));

        // O catálogo é lazy: só é montado quando alguém o resolve (o validador de boot, no StartAsync).
        // Assim AddUiTexts<T>() pode ser chamado antes ou depois deste método.
        services.TryAddSingleton(sp => UiTextCatalog.Build(
            sp.GetServices<IUiTextProvider>(),
            sp.GetRequiredService<EnabledLanguages>().Codes.ToList()));

        services.TryAddScoped(sp => new LanguagePreferenceService(sp.GetRequiredService<EnabledLanguages>().Codes));
        services.TryAddScoped<UiTextService>();

        services.TryAddEnumerable(ServiceDescriptor.Singleton<Microsoft.Extensions.Hosting.IHostedService, UiTextCatalogStartupValidator>());

        return services;
    }

    /// <summary>
    /// Registra um provedor de textos de interface. Cada pacote e cada app registra os seus. Registrar o mesmo
    /// provedor duas vezes tem o efeito de registrá-lo uma só vez.
    /// </summary>
    /// <typeparam name="TProvider">O tipo do provedor. Precisa ter um construtor público sem parâmetros ou resolvível pelo DI.</typeparam>
    /// <param name="services">A coleção de serviços.</param>
    /// <returns>A mesma coleção, para encadear chamadas.</returns>
    public static IServiceCollection AddUiTexts<TProvider>(this IServiceCollection services)
        where TProvider : class, IUiTextProvider
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddEnumerable(ServiceDescriptor.Singleton<IUiTextProvider, TProvider>());
        return services;
    }
}
