namespace Plataforma.Data.Tests;

public class AuditEventsTests
{
    [Fact]
    public void SharedAuditEvents_ContainOnlyUniversalEvents()
    {
        Assert.Equal("user.registered", AuditEvents.UserRegistered);
        Assert.Equal("user.login.success", AuditEvents.UserLoginSuccess);
        Assert.Equal("user.login.failed", AuditEvents.UserLoginFailed);
        Assert.Equal("user.locked", AuditEvents.UserLockedOut);
        Assert.Equal("user.password.changed", AuditEvents.UserPasswordChanged);
        Assert.Equal("user.password.reset", AuditEvents.UserPasswordReset);
        Assert.Equal("user.role.assigned", AuditEvents.UserRoleAssigned);
        Assert.Equal("user.role.removed", AuditEvents.UserRoleRemoved);
        Assert.Equal("user.deleted", AuditEvents.UserDeleted);
        Assert.Equal("user.external_login.linked", AuditEvents.UserLinkedExternalLogin);
        Assert.Equal("settings.changed", AuditEvents.SettingsChanged);

        Assert.Equal("User", AuditEntities.User);
        Assert.Equal("Setting", AuditEntities.Setting);
    }
}
