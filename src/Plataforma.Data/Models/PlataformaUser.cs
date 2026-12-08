using Microsoft.AspNetCore.Identity;

namespace Plataforma.Data.Models;

/// <summary>Usuário base da plataforma. Apps podem herdar para adicionar campos próprios.</summary>
public class PlataformaUser : IdentityUser
{
    /// <summary>Nome completo exibido pela aplicação.</summary>
    public string? FullName { get; set; }

    /// <summary>Data e hora UTC em que a conta foi criada.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
