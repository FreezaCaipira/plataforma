using System.ComponentModel.DataAnnotations;

namespace Plataforma.Data.Models;

/// <summary>Registro operacional ou de auditoria persistido pelo app.</summary>
public class AppLog
{
    /// <summary>Identificador do log.</summary>
    public int Id { get; set; }

    /// <summary>Instante UTC da gravação.</summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    /// <summary>Id do usuário que causou o evento, quando houver.</summary>
    public string? UserId { get; set; }

    /// <summary>Nível legado: Info, Warning ou Error.</summary>
    public string Level { get; set; } = "Info";

    /// <summary>Origem do log, por exemplo Auth ou Audit.</summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>Mensagem legível para operação.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Texto da exceção, quando houver.</summary>
    public string? Exception { get; set; }

    /// <summary>Nome estável do evento de auditoria.</summary>
    [StringLength(80)]
    public string? EventType { get; set; }

    /// <summary>Tipo lógico da entidade afetada.</summary>
    [StringLength(40)]
    public string? EntityType { get; set; }

    /// <summary>Id da entidade afetada, como texto.</summary>
    [StringLength(64)]
    public string? EntityId { get; set; }

    /// <summary>IP do request, truncado a 64 caracteres.</summary>
    [StringLength(64)]
    public string? IpAddress { get; set; }

    /// <summary>Trace id do request, truncado a 80 caracteres.</summary>
    [StringLength(80)]
    public string? CorrelationId { get; set; }

    /// <summary>Metadata estruturada serializada em JSON.</summary>
    public string? MetadataJson { get; set; }
}
