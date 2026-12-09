using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Plataforma.Core;
using Plataforma.Data.Auditing;
using Plataforma.Data.Models;

namespace Plataforma.Data.Services;

/// <summary>Grava logs operacionais e auditorias sem depender de ASP.NET ou de um contexto concreto do app.</summary>
public sealed class LogService
{
    private static readonly JsonSerializerOptions MetadataJsonOptions = new()
    {
        WriteIndented = false,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private readonly IPlataformaDbContextFactory _dbFactory;
    private readonly ILogger<LogService> _logger;
    private readonly IAuditContextAccessor _contextAccessor;
    private readonly IReadOnlyList<IAuditSink> _sinks;

    /// <summary>Cria o serviço de logs.</summary>
    /// <param name="dbFactory">Factory de contexto do app, adaptada pelo registro do Data.</param>
    /// <param name="logger">Logger operacional.</param>
    /// <param name="contextAccessor">Contexto de request, nulo por padrão fora de HTTP.</param>
    /// <param name="sinks">Sinks opcionais para métricas ou integrações do app.</param>
    public LogService(
        IPlataformaDbContextFactory dbFactory,
        ILogger<LogService> logger,
        IAuditContextAccessor? contextAccessor = null,
        IEnumerable<IAuditSink>? sinks = null)
    {
        _dbFactory = dbFactory;
        _logger = logger;
        _contextAccessor = contextAccessor ?? new NullAuditContextAccessor();
        _sinks = sinks?.ToList() ?? [];
    }

    /// <summary>Grava um log legado.</summary>
    /// <param name="message">Mensagem operacional.</param>
    /// <param name="source">Origem.</param>
    /// <param name="level">Nível Info, Warning ou Error.</param>
    /// <param name="userId">Usuário relacionado, se houver.</param>
    /// <param name="ex">Exceção relacionada, se houver.</param>
    /// <param name="ct">Cancelamento.</param>
    public async Task LogAsync(string message, string source = "App", string level = "Info", string? userId = null, Exception? ex = null, CancellationToken ct = default)
    {
        var log = new AppLog
        {
            UserId = userId,
            Level = level,
            Source = source,
            Message = message,
            Exception = ex?.ToString(),
        };

        FillContext(log);
        await PersistAsync(log, ex, ct);
    }

    /// <summary>Grava uma auditoria estruturada e chama os sinks depois da persistência.</summary>
    /// <param name="eventType">Nome estável do evento. Não pode ser vazio e aceita até 80 caracteres.</param>
    /// <param name="entityType">Tipo da entidade. Não pode ser vazio e aceita até 40 caracteres.</param>
    /// <param name="entityId">Id da entidade, se houver, até 64 caracteres.</param>
    /// <param name="message">Mensagem operacional.</param>
    /// <param name="actorUserId">Usuário que realizou a ação.</param>
    /// <param name="source">Origem do log.</param>
    /// <param name="level">Nível do log.</param>
    /// <param name="metadata">Objeto serializado como JSON e higienizado contra e-mail.</param>
    /// <param name="ex">Exceção relacionada.</param>
    /// <param name="ct">Cancelamento.</param>
    public async Task AuditAsync(
        string eventType,
        string entityType,
        string? entityId,
        string message,
        string? actorUserId = null,
        string source = "Audit",
        string level = "Info",
        object? metadata = null,
        Exception? ex = null,
        CancellationToken ct = default)
    {
        ValidateLength(eventType, 80, nameof(eventType));
        ValidateLength(entityType, 40, nameof(entityType));
        if (entityId is not null && entityId.Length > 64)
        {
            throw new ArgumentException("O id da entidade excede 64 caracteres.", nameof(entityId));
        }

        var log = new AppLog
        {
            UserId = actorUserId,
            Level = level,
            Source = source,
            Message = message,
            Exception = ex?.ToString(),
            EventType = eventType,
            EntityType = entityType,
            EntityId = entityId,
            MetadataJson = SerializeMetadata(metadata),
        };

        FillContext(log);
        await PersistAsync(log, ex, ct);
    }

    private async Task PersistAsync(AppLog log, Exception? ex, CancellationToken ct)
    {
        await using var db = await _dbFactory.CreateDbContextAsync(ct);
        db.Logs.Add(log);
        await db.SaveChangesAsync(ct);

        EmitToLoggingPipeline(log, ex);

        foreach (var sink in _sinks)
        {
            try
            {
                await sink.HandleAsync(log, ct);
            }
            catch (Exception sinkException)
            {
                _logger.LogError(sinkException, "Falha no sink de auditoria {SinkType}.", sink.GetType().Name);
            }
        }
    }

    private void FillContext(AppLog log)
    {
        log.IpAddress = Limit(_contextAccessor.IpAddress, 64);
        log.CorrelationId = Limit(_contextAccessor.CorrelationId, 80);
    }

    private string? SerializeMetadata(object? metadata)
    {
        if (metadata is null)
        {
            return null;
        }

        try
        {
            return PiiSanitizer.MaskEmailsInJson(JsonSerializer.Serialize(metadata, MetadataJsonOptions));
        }
        catch (Exception ex)
        {
            // Metadata é opcional: a auditoria segue sem ela. O aviso guarda só o tipo, nunca o conteúdo.
            // Sem a exceção como argumento: a mensagem dela pode trazer valores da metadata. Só tipos.
            _logger.LogWarning(
                "A metadata de auditoria do tipo {MetadataType} não pôde ser serializada ({ExceptionType}).",
                metadata.GetType().Name,
                ex.GetType().Name);
            return null;
        }
    }

    private void EmitToLoggingPipeline(AppLog log, Exception? ex)
    {
        var logLevel = log.Level switch
        {
            "Warning" => LogLevel.Warning,
            "Error" => LogLevel.Error,
            _ => LogLevel.Information,
        };

        if (ex is not null)
        {
            _logger.Log(logLevel, ex, "[{Source}] {Message}", log.Source, log.Message);
        }
        else
        {
            _logger.Log(logLevel, "[{Source}] {Message}", log.Source, log.Message);
        }
    }

    private static string? Limit(string? value, int maxLength)
        => value is null || value.Length <= maxLength ? value : value[..maxLength];

    private static void ValidateLength(string value, int maxLength, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("O valor não pode ser vazio.", parameterName);
        }

        if (value.Length > maxLength)
        {
            throw new ArgumentException($"O valor excede {maxLength} caracteres.", parameterName);
        }
    }
}
