namespace Plataforma.Web;

/// <summary>Nomes das políticas de rate limit registradas por <c>AddPlataformaWeb</c>.</summary>
public static class PlataformaRateLimitPolicies
{
    /// <summary>Política de autenticação (<c>RateLimit:Auth</c>).</summary>
    public const string Auth = "auth";

    /// <summary>Política de webhooks (<c>RateLimit:Webhook</c>).</summary>
    public const string Webhook = "webhook";
}
