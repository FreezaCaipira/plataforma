using System.ComponentModel.DataAnnotations;

namespace Plataforma.Data.Models;

/// <summary>Configuração persistida do app, identificada por chave.</summary>
public class AppSetting
{
    /// <summary>Chave única da configuração.</summary>
    [Key]
    [MaxLength(100)]
    public string Key { get; set; } = string.Empty;

    /// <summary>Valor da configuração.</summary>
    [MaxLength(512)]
    public string Value { get; set; } = string.Empty;
}
