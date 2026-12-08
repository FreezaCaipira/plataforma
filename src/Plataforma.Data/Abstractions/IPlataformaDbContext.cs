using Microsoft.EntityFrameworkCore;
using Plataforma.Data.Models;

namespace Plataforma.Data;

/// <summary>Parte do contexto compartilhada pelos serviços de auditoria e retenção.</summary>
public interface IPlataformaDbContext : IAsyncDisposable
{
    /// <summary>Logs operacionais e de auditoria.</summary>
    DbSet<AppLog> Logs { get; }

    /// <summary>Configurações persistidas do app.</summary>
    DbSet<AppSetting> AppSettings { get; }

    /// <summary>Grava as mudanças pendentes.</summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>Factory não genérica usada pelos serviços compartilhados.</summary>
public interface IPlataformaDbContextFactory
{
    /// <summary>Cria um contexto novo e assíncrono.</summary>
    Task<IPlataformaDbContext> CreateDbContextAsync(CancellationToken cancellationToken = default);
}
