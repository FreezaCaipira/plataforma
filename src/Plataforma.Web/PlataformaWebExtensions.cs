using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Plataforma.Data.Auditing;
using Serilog;
using Serilog.Sinks.OpenTelemetry;
using System.Threading.RateLimiting;

namespace Plataforma.Web;

/// <summary>Registro e pipeline do <c>Plataforma.Web</c>.</summary>
public static class PlataformaWebExtensions
{
    private static readonly string[] IgnoredTracePrefixes = ["/health", "/_framework", "/_blazor"];

    /// <summary>
    /// Registra opções validadas no boot, Serilog (console, arquivo e OTLP se houver endpoint), OpenTelemetry (só
    /// com endpoint), rate limiter, compressão, health checks, encaminhamento de proxy e o contexto de auditoria HTTP.
    /// </summary>
    /// <param name="builder">O builder da aplicação.</param>
    /// <returns>O mesmo builder, para encadeamento.</returns>
    public static WebApplicationBuilder AddPlataformaWeb(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var section = builder.Configuration.GetSection(PlataformaWebOptions.SectionName);
        builder.Services.AddOptions<PlataformaWebOptions>()
            .Bind(section)
            .ValidateOnStart();
        builder.Services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<PlataformaWebOptions>, PlataformaWebOptionsValidator>());

        // Valores usados já no registro. A validação completa roda no StartAsync, por ValidateOnStart.
        var settings = section.Get<PlataformaWebOptions>() ?? new PlataformaWebOptions();

        AddSerilog(builder, settings);
        AddOpenTelemetry(builder, settings);
        AddRateLimiter(builder, settings);

        builder.Services.AddResponseCompression(options => options.EnableForHttps = settings.Compression.EnableForHttps);
        builder.Services.AddHealthChecks();
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            if (settings.ForwardedHeaders.TrustAllProxies)
            {
                options.KnownIPNetworks.Clear();
                options.KnownProxies.Clear();
            }
        });

        // Replace (e não TryAdd): o accessor HTTP vence o padrão nulo do Data em qualquer ordem de chamada.
        builder.Services.AddHttpContextAccessor();
        builder.Services.Replace(ServiceDescriptor.Singleton<IAuditContextAccessor, HttpAuditContextAccessor>());

        return builder;
    }

    /// <summary>
    /// Monta o pipeline na ordem fixa: exceção e HSTS (fora de Development), forwarded headers, HTTPS (fora de
    /// Development), compressão (fora de Development), headers e CSP, rate limiter e <c>/health</c>.
    /// </summary>
    /// <param name="app">A aplicação.</param>
    /// <returns>A mesma aplicação, para encadeamento.</returns>
    public static WebApplication UsePlataformaWeb(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/error");
            app.UseHsts();
        }

        app.UseForwardedHeaders();

        if (!app.Environment.IsDevelopment())
        {
            app.UseHttpsRedirection();
            app.UseResponseCompression();
        }

        app.UseMiddleware<CspHeadersMiddleware>();
        app.UseRateLimiter();
        app.MapHealthChecks("/health");

        return app;
    }

    private static void AddSerilog(WebApplicationBuilder builder, PlataformaWebOptions settings)
    {
        builder.Host.UseSerilog((_, configuration) =>
        {
            configuration
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft.AspNetCore", Serilog.Events.LogEventLevel.Warning)
                .Enrich.FromLogContext()
                .WriteTo.Console()
                .WriteTo.File(
                    Path.Combine("logs", $"{settings.ServiceName}-.log"),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 30);

            if (!string.IsNullOrWhiteSpace(settings.Otel.Endpoint))
            {
                configuration.WriteTo.OpenTelemetry(otel =>
                {
                    otel.Endpoint = settings.Otel.Endpoint;
                    otel.Protocol = OtlpProtocol.HttpProtobuf;
                    otel.ResourceAttributes = new Dictionary<string, object>
                    {
                        ["service.name"] = settings.ServiceName,
                        ["deployment.environment.name"] = settings.Otel.Environment,
                    };
                });
            }
        });
    }

    private static void AddOpenTelemetry(WebApplicationBuilder builder, PlataformaWebOptions settings)
    {
        // Sem endpoint, nada é registrado: nenhum provider, nenhum exportador.
        if (string.IsNullOrWhiteSpace(settings.Otel.Endpoint))
        {
            return;
        }

        var endpoint = new Uri(settings.Otel.Endpoint);
        var headers = settings.Otel.Headers;

        var otel = builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(settings.ServiceName)
                .AddAttributes(new Dictionary<string, object> { ["deployment.environment.name"] = settings.Otel.Environment }))
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation(options =>
                    options.Filter = context => !IsIgnoredTracePath(context.Request.Path))
                .AddHttpClientInstrumentation()
                .AddOtlpExporter(exporter =>
                {
                    exporter.Endpoint = endpoint;
                    exporter.Headers = headers;
                }))
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation();
                foreach (var meter in settings.Otel.Meters)
                {
                    metrics.AddMeter(meter);
                }

                metrics.AddOtlpExporter(exporter =>
                {
                    exporter.Endpoint = endpoint;
                    exporter.Headers = headers;
                });
            });
    }

    private static bool IsIgnoredTracePath(PathString path)
        => IgnoredTracePrefixes.Any(prefix => path.StartsWithSegments(prefix, StringComparison.OrdinalIgnoreCase));

    private static void AddRateLimiter(WebApplicationBuilder builder, PlataformaWebOptions settings)
    {
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddFixedWindowLimiter(PlataformaRateLimitPolicies.Auth, limiter => ConfigureWindow(limiter, settings.RateLimit.Auth));
            options.AddFixedWindowLimiter(PlataformaRateLimitPolicies.Webhook, limiter => ConfigureWindow(limiter, settings.RateLimit.Webhook));
        });
    }

    private static void ConfigureWindow(FixedWindowRateLimiterOptions limiter, RateLimitPolicySettings policy)
    {
        limiter.PermitLimit = policy.PermitLimit;
        limiter.Window = TimeSpan.FromSeconds(policy.WindowSeconds);
        limiter.QueueLimit = 0;
    }
}
