using Microsoft.Extensions.Options;

namespace Plataforma.Web;

/// <summary>Configuração do Plataforma.Web, lida da seção <c>Plataforma:Web</c>.</summary>
public sealed class PlataformaWebOptions
{
    /// <summary>Nome da seção de configuração.</summary>
    public const string SectionName = "Plataforma:Web";

    /// <summary>Nome do serviço. Usado no nome dos logs e no resource do OpenTelemetry. Obrigatório.</summary>
    public string ServiceName { get; set; } = string.Empty;

    /// <summary>Origens extras da Content-Security-Policy. Cada item precisa começar com <c>https://</c>.</summary>
    public CspSettings Csp { get; set; } = new();

    /// <summary>Confiança em cabeçalhos de proxy. Padrão desligado.</summary>
    public ForwardedHeadersSettings ForwardedHeaders { get; set; } = new();

    /// <summary>Limites de requisições por janela.</summary>
    public RateLimitSettings RateLimit { get; set; } = new();

    /// <summary>Compressão de resposta. Padrão desligado em HTTPS, por causa do ataque BREACH.</summary>
    public CompressionSettings Compression { get; set; } = new();

    /// <summary>Exportação de traces e métricas. Sem <c>Endpoint</c>, nada é exportado.</summary>
    public OtelSettings Otel { get; set; } = new();
}

/// <summary>Origens extras permitidas pela CSP, por diretiva.</summary>
public sealed class CspSettings
{
    /// <summary>Origens extras de <c>script-src</c>.</summary>
    public List<string> ScriptSources { get; set; } = [];

    /// <summary>Origens extras de <c>style-src</c>.</summary>
    public List<string> StyleSources { get; set; } = [];

    /// <summary>Origens extras de <c>font-src</c>.</summary>
    public List<string> FontSources { get; set; } = [];

    /// <summary>Origens extras de <c>img-src</c>.</summary>
    public List<string> ImgSources { get; set; } = [];

    /// <summary>Origens extras de <c>connect-src</c>.</summary>
    public List<string> ConnectSources { get; set; } = [];

    /// <summary>Origens extras de <c>form-action</c>.</summary>
    public List<string> FormActions { get; set; } = [];
}

/// <summary>Confiança em cabeçalhos <c>X-Forwarded-*</c>.</summary>
public sealed class ForwardedHeadersSettings
{
    /// <summary>
    /// Quando <c>true</c>, aceita <c>X-Forwarded-For</c> e <c>X-Forwarded-Proto</c> de qualquer proxy. Padrão
    /// <c>false</c>. Deve ser ligado só por apps que rodam atrás de um proxy conhecido (o template liga).
    /// </summary>
    public bool TrustAllProxies { get; set; }
}

/// <summary>Limites nomeados de requisições.</summary>
public sealed class RateLimitSettings
{
    /// <summary>Política de autenticação. Padrão: 20 requisições por 60 segundos.</summary>
    public RateLimitPolicySettings Auth { get; set; } = new() { PermitLimit = 20 };

    /// <summary>Política de webhooks. Padrão: 30 requisições por 60 segundos.</summary>
    public RateLimitPolicySettings Webhook { get; set; } = new() { PermitLimit = 30 };
}

/// <summary>Uma janela fixa de limite.</summary>
public sealed class RateLimitPolicySettings
{
    /// <summary>Requisições permitidas por janela. Maior que zero.</summary>
    public int PermitLimit { get; set; } = 20;

    /// <summary>Duração da janela em segundos. Maior que zero.</summary>
    public int WindowSeconds { get; set; } = 60;
}

/// <summary>Compressão de resposta.</summary>
public sealed class CompressionSettings
{
    /// <summary>Liga a compressão também em HTTPS. Padrão <c>false</c>, por causa do ataque BREACH.</summary>
    public bool EnableForHttps { get; set; }
}

/// <summary>Exportação de OpenTelemetry.</summary>
public sealed class OtelSettings
{
    /// <summary>Endpoint OTLP. Vazio desliga a exportação. Quando preenchido, precisa ser uma URI absoluta.</summary>
    public string Endpoint { get; set; } = string.Empty;

    /// <summary>Cabeçalhos do OTLP no formato <c>chave=valor,chave2=valor2</c>.</summary>
    public string Headers { get; set; } = string.Empty;

    /// <summary>Nome do ambiente, enviado como <c>deployment.environment.name</c>. Padrão <c>production</c>.</summary>
    public string Environment { get; set; } = "production";

    /// <summary>Nomes dos meters adicionais a exportar.</summary>
    public List<string> Meters { get; set; } = [];
}

/// <summary>Valida <see cref="PlataformaWebOptions"/> no boot. Um erro impede o host de subir.</summary>
internal sealed class PlataformaWebOptionsValidator : IValidateOptions<PlataformaWebOptions>
{
    public ValidateOptionsResult Validate(string? name, PlataformaWebOptions options)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.ServiceName))
        {
            errors.Add("Plataforma:Web:ServiceName é obrigatório.");
        }

        ValidateSources("ScriptSources", options.Csp.ScriptSources, errors);
        ValidateSources("StyleSources", options.Csp.StyleSources, errors);
        ValidateSources("FontSources", options.Csp.FontSources, errors);
        ValidateSources("ImgSources", options.Csp.ImgSources, errors);
        ValidateSources("ConnectSources", options.Csp.ConnectSources, errors);
        ValidateSources("FormActions", options.Csp.FormActions, errors);

        ValidatePolicy("Auth", options.RateLimit.Auth, errors);
        ValidatePolicy("Webhook", options.RateLimit.Webhook, errors);

        if (!string.IsNullOrWhiteSpace(options.Otel.Endpoint)
            && !Uri.TryCreate(options.Otel.Endpoint, UriKind.Absolute, out _))
        {
            errors.Add("Plataforma:Web:Otel:Endpoint precisa ser uma URI absoluta.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }

    private static void ValidateSources(string directive, IEnumerable<string> sources, List<string> errors)
    {
        foreach (var source in sources)
        {
            if (!source.StartsWith("https://", StringComparison.Ordinal) || source.Length <= "https://".Length)
            {
                errors.Add($"Plataforma:Web:Csp:{directive} aceita só origens que começam com https://. Valor recusado: '{source}'.");
            }
            else if (source.Any(c => c is ' ' or ';' or ',' or '\t'))
            {
                errors.Add($"Plataforma:Web:Csp:{directive} não aceita espaço, vírgula ou ponto e vírgula. Valor recusado: '{source}'.");
            }
        }
    }

    private static void ValidatePolicy(string name, RateLimitPolicySettings policy, List<string> errors)
    {
        if (policy.PermitLimit <= 0)
        {
            errors.Add($"Plataforma:Web:RateLimit:{name}:PermitLimit deve ser maior que zero.");
        }

        if (policy.WindowSeconds <= 0)
        {
            errors.Add($"Plataforma:Web:RateLimit:{name}:WindowSeconds deve ser maior que zero.");
        }
    }
}
