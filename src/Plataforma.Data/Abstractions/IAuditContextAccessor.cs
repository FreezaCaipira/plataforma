namespace Plataforma.Data.Auditing;

/// <summary>Contexto mínimo que a camada Data pode usar sem depender de ASP.NET.</summary>
public interface IAuditContextAccessor
{
    /// <summary>IP do request atual, se existir.</summary>
    string? IpAddress { get; }

    /// <summary>Id de correlação do request atual, se existir.</summary>
    string? CorrelationId { get; }
}

/// <summary>Contexto vazio usado fora de HTTP, como em workers.</summary>
public sealed class NullAuditContextAccessor : IAuditContextAccessor
{
    /// <inheritdoc />
    public string? IpAddress => null;

    /// <inheritdoc />
    public string? CorrelationId => null;
}

/// <summary>Recebe uma cópia do log depois que a auditoria foi persistida.</summary>
public interface IAuditSink
{
    /// <summary>Processa o log sem impedir a gravação quando o sink falhar.</summary>
    Task HandleAsync(Models.AppLog log, CancellationToken cancellationToken = default);
}
