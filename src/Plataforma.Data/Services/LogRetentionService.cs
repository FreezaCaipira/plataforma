using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Plataforma.Data.Configuration;

namespace Plataforma.Data.Services;

/// <summary>Worker que anonimiza IPs e remove logs operacionais conforme <see cref="LogRetentionOptions"/>.</summary>
public sealed class LogRetentionService : BackgroundService
{
    private readonly IPlataformaDbContextFactory _dbFactory;
    private readonly ILogger<LogRetentionService> _logger;
    private readonly IOptions<LogRetentionOptions> _options;

    /// <summary>Cria o worker de retenção.</summary>
    public LogRetentionService(IPlataformaDbContextFactory dbFactory, ILogger<LogRetentionService> logger, IOptions<LogRetentionOptions> options)
    {
        _dbFactory = dbFactory;
        _logger = logger;
        _options = options;
    }

    /// <summary>Executa um ciclo, exposto para testes e para jobs administrativos.</summary>
    public async Task RunOnceAsync(CancellationToken ct = default)
    {
        var options = _options.Value;
        var now = DateTime.UtcNow;
        var ipCutoff = now.AddDays(-options.AnonymizeIpAfterDays);
        var purgeCutoff = now.AddDays(-options.PurgeAfterDays);

        await using var db = await _dbFactory.CreateDbContextAsync(ct);

        var anonymized = await db.Logs
            .Where(log => log.Timestamp < ipCutoff && log.IpAddress != null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(log => log.IpAddress, (string?)null), ct);

        var purgeQuery = db.Logs.Where(log => log.Timestamp < purgeCutoff
            && (log.EventType == null || !options.ProtectedEventPrefixes.Any(prefix => log.EventType.StartsWith(prefix))));
        var purged = await purgeQuery.ExecuteDeleteAsync(ct);

        if (anonymized > 0)
        {
            _logger.LogInformation("{Count} log(s) tiveram o IP anonimizado.", anonymized);
        }

        if (purged > 0)
        {
            _logger.LogInformation("{Count} log(s) operacional(is) foram removidos.", purged);
        }
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(_options.Value.InitialDelay, stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro durante a política de retenção de logs.");
            }

            await Task.Delay(_options.Value.Interval, stoppingToken);
        }
    }
}
