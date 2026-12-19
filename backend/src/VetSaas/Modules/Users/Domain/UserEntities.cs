using System.ComponentModel.DataAnnotations.Schema;
using VetSaas.Modules.Employees.Domain;

namespace VetSaas.Modules.Users.Domain;

/// <summary>Roles del sistema. Los nombres viajan tal cual en el JWT y en la API.</summary>
public enum RoleName
{
    ROLE_USER,
    ROLE_ADMIN,
    ROLE_VETERINARIAN,
    ROLE_ASSISTANT,
    ROLE_RECEPTIONIST,
    ROLE_MANAGER,
    ROLE_GROOMER,
    ROLE_SUPERVISOR,
    ROLE_WAREHOUSE,
    ROLE_CASHIER
}

public static class RoleNameExtensions
{
    public static string Label(this RoleName role) => role switch
    {
        RoleName.ROLE_USER => "Cliente",
        RoleName.ROLE_ADMIN => "Administrador",
        RoleName.ROLE_VETERINARIAN => "Veterinario",
        RoleName.ROLE_ASSISTANT => "Asistente",
        RoleName.ROLE_RECEPTIONIST => "Recepcionista",
        RoleName.ROLE_MANAGER => "Gerente",
        RoleName.ROLE_GROOMER => "Peluquero",
        RoleName.ROLE_SUPERVISOR => "Supervisor",
        RoleName.ROLE_WAREHOUSE => "Encargado",
        RoleName.ROLE_CASHIER => "Cajero",
        _ => role.ToString()
    };
}

[Table("roles")]
public class Role
{
    public long Id { get; set; }
    public RoleName Name { get; set; }
}

[Table("users")]
public class User
{
    public long Id { get; set; }
    /// <summary>Correo con el que entra: normalizado (trim + minúsculas) y único en la empresa.</summary>
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
    public ICollection<Role> Roles { get; set; } = new HashSet<Role>();
    public long EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public bool IsActive { get; set; } = true;
    /// <summary>Último cambio o recuperación de contraseña (UTC).</summary>
    public DateTime? PasswordChangedAt { get; set; }
}

/// <summary>
/// Refresh token opaco de una sesión (ADR 0003): solo se guarda su SHA-256. Cada uso lo revoca y emite otro de la misma
/// familia; si llega uno ya revocado (reuso) se revoca toda la familia.
/// </summary>
[Table("refresh_tokens")]
public class RefreshToken
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public User User { get; set; } = null!;
    public string TokenHash { get; set; } = null!;
    /// <summary>Todas las rotaciones de un mismo inicio de sesión comparten familia.</summary>
    public Guid FamilyId { get; set; }
    /// <summary>Sucursal elegida en la sesión, para emitir el siguiente access token.</summary>
    public long? BranchId { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    /// <summary>rotated · logout · reuse · password_changed · password_reset · user_disabled · sessions_revoked</summary>
    public string? RevokedReason { get; set; }
    public string? CreatedByIp { get; set; }
}

/// <summary>Enlace de recuperación de contraseña: hash SHA-256 del token, 60 minutos, un solo uso.</summary>
[Table("password_reset_tokens")]
public class PasswordResetToken
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public User User { get; set; } = null!;
    public string TokenHash { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
    /// <summary>Se invalida al pedir uno nuevo o al cambiar la contraseña.</summary>
    public DateTime? InvalidatedAt { get; set; }
    public string? RequestedIp { get; set; }
}
