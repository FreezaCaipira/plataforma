using Microsoft.Extensions.Options;

namespace Plataforma.Data.Configuration;

/// <summary>Política de anonimização e retenção dos logs.</summary>
public sealed class LogRetentionOptions
{
    /// <summary>Seção de configuração: <c>Plataforma:Data:LogRetention</c>.</summary>
    public const string SectionName = "Plataforma:Data:LogRetention";

    /// <summary>Depois de quantos dias o IP deve ser anonimizado. Padrão: 30.</summary>
    public int AnonymizeIpAfterDays { get; set; } = 30;

    /// <summary>Depois de quantos dias o log operacional deve ser removido. Padrão: 90.</summary>
    public int PurgeAfterDays { get; set; } = 90;

    /// <summary>Prefixos de eventos que nunca são removidos. Padrão: payment. e order.</summary>
    public string[] ProtectedEventPrefixes { get; set; } = ["payment.", "order."];

    /// <summary>Intervalo entre ciclos do worker. Padrão: 24 horas.</summary>
    public TimeSpan Interval { get; set; } = TimeSpan.FromHours(24);

    /// <summary>Atraso antes do primeiro ciclo. Padrão: 2 minutos.</summary>
    public TimeSpan InitialDelay { get; set; } = TimeSpan.FromMinutes(2);
}

/// <summary>Valida a política de retenção no boot.</summary>
public sealed class LogRetentionOptionsValidator : IValidateOptions<LogRetentionOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, LogRetentionOptions options)
    {
        var errors = new List<string>();
        if (options.AnonymizeIpAfterDays <= 0)
        {
            errors.Add("Plataforma:Data:LogRetention:AnonymizeIpAfterDays deve ser maior que zero.");
        }

        if (options.PurgeAfterDays <= 0)
        {
            errors.Add("Plataforma:Data:LogRetention:PurgeAfterDays deve ser maior que zero.");
        }

        if (options.AnonymizeIpAfterDays > options.PurgeAfterDays)
        {
            errors.Add("Plataforma:Data:LogRetention:AnonymizeIpAfterDays não pode passar de PurgeAfterDays.");
        }

        if (options.ProtectedEventPrefixes is null || options.ProtectedEventPrefixes.Length == 0
            || options.ProtectedEventPrefixes.Any(string.IsNullOrWhiteSpace))
        {
            errors.Add("Plataforma:Data:LogRetention:ProtectedEventPrefixes precisa ter somente prefixos não vazios.");
        }

        if (options.Interval <= TimeSpan.Zero)
        {
            errors.Add("Plataforma:Data:LogRetention:Interval deve ser maior que zero.");
        }

        if (options.InitialDelay < TimeSpan.Zero)
        {
            errors.Add("Plataforma:Data:LogRetention:InitialDelay não pode ser negativo.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
