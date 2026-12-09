using Microsoft.AspNetCore.Http;
using Plataforma.Data.Auditing;

namespace Plataforma.Web;

/// <summary>
/// Lê o IP e o id de correlação da requisição atual. Os limites de 64 e 80 caracteres são aplicados pelo
/// <c>LogService</c>, não aqui.
/// </summary>
public sealed class HttpAuditContextAccessor(IHttpContextAccessor httpContextAccessor) : IAuditContextAccessor
{
    /// <inheritdoc />
    public string? IpAddress => httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();

    /// <inheritdoc />
    public string? CorrelationId => httpContextAccessor.HttpContext?.TraceIdentifier;
}
