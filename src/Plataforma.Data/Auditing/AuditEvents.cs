namespace Plataforma.Data.Auditing;

/// <summary>Eventos universais compartilhados entre os apps.</summary>
public static class AuditEvents
{
    /// <summary>Conta criada.</summary>
    public const string UserRegistered = "user.registered";
    /// <summary>Login bem-sucedido.</summary>
    public const string UserLoginSuccess = "user.login.success";
    /// <summary>Login recusado.</summary>
    public const string UserLoginFailed = "user.login.failed";
    /// <summary>Login externo vinculado.</summary>
    public const string UserLinkedExternalLogin = "user.external_login.linked";
    /// <summary>Conta bloqueada.</summary>
    public const string UserLockedOut = "user.locked";
    /// <summary>Senha alterada.</summary>
    public const string UserPasswordChanged = "user.password.changed";
    /// <summary>Senha redefinida.</summary>
    public const string UserPasswordReset = "user.password.reset";
    /// <summary>Papel atribuído.</summary>
    public const string UserRoleAssigned = "user.role.assigned";
    /// <summary>Papel removido.</summary>
    public const string UserRoleRemoved = "user.role.removed";
    /// <summary>Usuário excluído.</summary>
    public const string UserDeleted = "user.deleted";
    /// <summary>Configuração alterada.</summary>
    public const string SettingsChanged = "settings.changed";
}

/// <summary>Tipos de entidade universais compartilhados entre os apps.</summary>
public static class AuditEntities
{
    /// <summary>Usuário.</summary>
    public const string User = "User";
    /// <summary>Configuração.</summary>
    public const string Setting = "Setting";
}
