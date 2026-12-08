namespace Plataforma.Data.Tests;

/// <summary>
/// Caracterização do contrato portado do Confirmai: os campos compartilhados de usuário, log e configuração
/// precisam continuar com estes nomes, tipos e valores padrão antes de qualquer melhoria.
/// </summary>
public class DataCharacterizationTests
{
    [Fact]
    public void PlataformaUser_HasIdentityFieldsAndSharedProfileFields()
    {
        var user = new PlataformaUser();

        Assert.Null(user.FullName);
        Assert.Equal(DateTimeKind.Utc, user.CreatedAt.Kind);
        Assert.NotEqual(default, user.CreatedAt);
        Assert.IsAssignableFrom<Microsoft.AspNetCore.Identity.IdentityUser>(user);
    }

    [Fact]
    public void AppLog_HasLegacyAndAuditFieldsWithExpectedDefaults()
    {
        var log = new AppLog();

        Assert.Equal("Info", log.Level);
        Assert.Equal(string.Empty, log.Source);
        Assert.Equal(string.Empty, log.Message);
        Assert.Equal(DateTimeKind.Utc, log.Timestamp.Kind);
        Assert.Null(log.EventType);
        Assert.Null(log.EntityType);
        Assert.Null(log.EntityId);
        Assert.Null(log.MetadataJson);
    }

    [Fact]
    public void AppSetting_UsesKeyAsIdentityAndEmptyValueByDefault()
    {
        var setting = new AppSetting();

        Assert.Equal(string.Empty, setting.Key);
        Assert.Equal(string.Empty, setting.Value);
    }
}
