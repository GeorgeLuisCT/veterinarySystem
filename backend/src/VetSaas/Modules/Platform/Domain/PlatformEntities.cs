using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using VetSaas.Shared.Infrastructure.Tenancy;

namespace VetSaas.Modules.Platform.Domain;

/// <summary>Empresa cliente de la plataforma. Vive en el schema «platform»; sus datos de negocio, en su propio schema.</summary>
[Table("tenants")]
public class Tenant
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Identificador público con el que la empresa inicia sesión (minúsculas, números y guiones).</summary>
    [MaxLength(40)]
    public string Slug { get; set; } = null!;

    [MaxLength(160)]
    public string Name { get; set; } = null!;

    /// <summary>Schema de PostgreSQL con todos los datos de la empresa.</summary>
    [MaxLength(63)]
    public string SchemaName { get; set; } = null!;

    public TenantStatus Status { get; set; } = TenantStatus.PROVISIONING;

    /// <summary>Código del plan base vigente (p. ej. «clinica»).</summary>
    [MaxLength(50)]
    public string PlanCode { get; set; } = "clinica";

    /// <summary>Fin de la prueba gratis (UTC). Solo cuenta mientras el estado guardado es TRIAL.</summary>
    public DateTime? TrialEndsAt { get; set; }

    /// <summary>Fin del período pagado vigente (UTC), cuando tiene suscripción activa.</summary>
    public DateTime? RenewsAt { get; set; }

    [MaxLength(11)]
    public string? Ruc { get; set; }

    [MaxLength(160)]
    public string? ContactEmail { get; set; }

    [MaxLength(30)]
    public string? ContactPhone { get; set; }

    /// <summary>Notas internas del equipo de plataforma; la empresa no las ve.</summary>
    [MaxLength(2000)]
    public string? InternalNotes { get; set; }

    [MaxLength(500)]
    public string? SuspensionReason { get; set; }

    public DateTime? SuspendedAt { get; set; }

    /// <summary>Tokens emitidos antes de esta fecha (UTC) dejan de valer: «cerrar todas las sesiones».</summary>
    public DateTime? SessionsRevokedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public TenantStatus EffectiveStatus(DateTime utcNow) => TenantStatusRules.Effective(Status, TrialEndsAt, utcNow);

    public TenantInfo ToInfo() => new(Id, Slug, Name, SchemaName, Status, TrialEndsAt, SessionsRevokedAt);
}

/// <summary>Rol en el equipo de plataforma.</summary>
public enum PlatformRole
{
    /// <summary>Todo: planes, suspender/reactivar, pagos, reembolsos, facturación y equipo.</summary>
    OWNER,
    /// <summary>Soporte: consultar, editar datos y notas, extender prueba, cerrar sesiones, habilitar usuarios, impersonar (auditado).</summary>
    SUPPORT,
}

/// <summary>Usuario del panel de plataforma (superadmin). No pertenece a ninguna empresa.</summary>
[Table("platform_admins")]
public class PlatformAdmin
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [MaxLength(160)]
    public string Email { get; set; } = null!;

    [MaxLength(160)]
    public string Name { get; set; } = null!;

    public string PasswordHash { get; set; } = null!;

    public PlatformRole Role { get; set; } = PlatformRole.OWNER;

    public bool IsActive { get; set; } = true;

    /// <summary>Secreto TOTP cifrado (AES-GCM). Se guarda al iniciar la configuración del 2FA y vale cuando <see cref="TotpEnabled"/>.</summary>
    [MaxLength(200)]
    public string? TotpSecret { get; set; }

    public bool TotpEnabled { get; set; }

    public DateTime? LastLoginAt { get; set; }

    /// <summary>Tokens emitidos antes de esta fecha (UTC) dejan de valer: al deshabilitar o cambiar la contraseña.</summary>
    public DateTime? SessionsRevokedAt { get; set; }

    public DateTime CreatedAt { get; set; }
}

/// <summary>Toda acción del equipo de plataforma: quién, desde dónde, sobre qué empresa y qué cambió. Global, sin empresa propia.</summary>
[Table("platform_audit_logs")]
public class PlatformAuditLog
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid? ActorId { get; set; }

    [MaxLength(160)]
    public string ActorEmail { get; set; } = "";

    /// <summary>Código de la acción: <c>tenant.suspend</c>, <c>team.create</c>, <c>impersonation.start</c>…</summary>
    [MaxLength(60)]
    public string Action { get; set; } = "";

    [MaxLength(40)]
    public string TargetType { get; set; } = "";

    [MaxLength(64)]
    public string? TargetId { get; set; }

    /// <summary>Empresa afectada, para ver el historial de una empresa.</summary>
    public Guid? TenantId { get; set; }

    [MaxLength(500)]
    public string Summary { get; set; } = "";

    /// <summary>Detalle en JSON (valores anteriores y nuevos, motivo…).</summary>
    public string? Metadata { get; set; }

    [MaxLength(64)]
    public string? IpAddress { get; set; }

    public DateTime CreatedAt { get; set; }
}

/// <summary>Refresh token opaco de un superadmin (hash SHA-256, 30 días, rotativo por familia).</summary>
[Table("platform_refresh_tokens")]
public class PlatformRefreshToken
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid AdminId { get; set; }

    [MaxLength(64)]
    public string TokenHash { get; set; } = null!;

    public Guid FamilyId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }

    [MaxLength(30)]
    public string? RevokedReason { get; set; }

    [MaxLength(64)]
    public string? CreatedByIp { get; set; }
}

/// <summary>Enlace de recuperación de contraseña de un superadmin (hash SHA-256, 60 minutos, un solo uso).</summary>
[Table("platform_password_reset_tokens")]
public class PlatformPasswordResetToken
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid AdminId { get; set; }

    [MaxLength(64)]
    public string TokenHash { get; set; } = null!;

    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
    public DateTime? InvalidatedAt { get; set; }

    [MaxLength(64)]
    public string? RequestedIp { get; set; }
}
