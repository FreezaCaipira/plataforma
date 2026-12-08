using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Plataforma.Data.Models;

namespace Plataforma.Data;

/// <summary>
/// Contexto base com Identity, Data Protection, logs e configurações. O app herda dele para adicionar suas entidades.
/// Não contém regras de negócio em <c>SaveChanges</c>.
/// </summary>
/// <typeparam name="TUser">Tipo de usuário do app.</typeparam>
public class PlataformaDbContext<TUser> : IdentityDbContext<TUser>, IDataProtectionKeyContext, IPlataformaDbContext
    where TUser : PlataformaUser
{
    /// <summary>Cria o contexto com as opções fornecidas pelo app.</summary>
    /// <param name="options">Opções do EF Core.</param>
    public PlataformaDbContext(DbContextOptions options)
        : base(options)
    {
    }

    /// <inheritdoc />
    public DbSet<AppLog> Logs => Set<AppLog>();

    /// <inheritdoc />
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();

    /// <summary>Chaves usadas pelo ASP.NET Data Protection.</summary>
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<TUser>().Property(u => u.FullName).HasMaxLength(200);
        modelBuilder.Entity<TUser>().Property(u => u.CreatedAt).IsRequired();

        modelBuilder.Entity<AppLog>(entity =>
        {
            entity.Property(l => l.MetadataJson).HasColumnType("jsonb");
            entity.HasIndex(l => l.Timestamp);
            entity.HasIndex(l => l.EventType);
            entity.HasIndex(l => new { l.EntityType, l.EntityId });
            entity.HasIndex(l => new { l.EventType, l.Timestamp });
            entity.HasOne<TUser>()
                .WithMany()
                .HasForeignKey(l => l.UserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<AppSetting>(entity =>
        {
            entity.HasKey(s => s.Key);
            entity.Property(s => s.Key).HasMaxLength(100);
            entity.Property(s => s.Value).HasMaxLength(512);
        });
    }
}
