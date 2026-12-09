using System.Security.Cryptography;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Plataforma.Web;

/// <summary>Lê o nonce de CSP da requisição atual, gerado pelo middleware de headers.</summary>
public static class HttpContextCspNonceExtensions
{
    /// <summary>Devolve o nonce da requisição, ou <c>null</c> se o middleware de headers não rodou.</summary>
    /// <param name="context">Contexto HTTP da requisição.</param>
    public static string? GetCspNonce(this HttpContext context)
        => context.Items.TryGetValue(CspHeadersMiddleware.NonceItemKey, out var value) ? value as string : null;
}

/// <summary>
/// Define os headers de segurança e a CSP de cada resposta, com um nonce novo por requisição (16 bytes aleatórios).
/// Nenhuma origem externa é fixa aqui: as origens vêm de <see cref="CspSettings"/>.
/// </summary>
internal sealed class CspHeadersMiddleware(
    RequestDelegate next,
    IOptions<PlataformaWebOptions> options,
    IHostEnvironment environment)
{
    /// <summary>Chave de <c>HttpContext.Items</c> onde fica o nonce.</summary>
    public const string NonceItemKey = "csp-nonce";

    public async Task InvokeAsync(HttpContext context)
    {
        var nonce = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
        context.Items[NonceItemKey] = nonce;

        var headers = context.Response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        headers["Content-Security-Policy"] = BuildCsp(nonce, options.Value.Csp, environment.IsDevelopment());

        await next(context);
    }

    internal static string BuildCsp(string nonce, CspSettings csp, bool isDevelopment)
    {
        var connect = isDevelopment ? "connect-src 'self' wss: ws:" : "connect-src 'self' wss:";

        var directives = new[]
        {
            "default-src 'self'",
            $"script-src 'self' 'nonce-{nonce}'" + Extra(csp.ScriptSources),
            "style-src 'self' 'unsafe-inline'" + Extra(csp.StyleSources),
            "font-src 'self'" + Extra(csp.FontSources),
            "img-src 'self' data: blob:" + Extra(csp.ImgSources),
            connect + Extra(csp.ConnectSources),
            "frame-ancestors 'none'",
            "base-uri 'self'",
            "form-action 'self'" + Extra(csp.FormActions),
        };

        return string.Join("; ", directives);
    }

    private static string Extra(IEnumerable<string> sources)
        => string.Concat(sources.Select(source => " " + source));
}
