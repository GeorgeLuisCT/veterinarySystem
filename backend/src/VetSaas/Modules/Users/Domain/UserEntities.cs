using System.ComponentModel.DataAnnotations.Schema;
using VetSaas.Modules.Employees.Domain;
using VetSaas.Shared.Infrastructure.Security;

namespace VetSaas.Modules.Users.Domain;

/// <summary>
/// Rol de la clínica: un conjunto editable de permisos del catálogo (<see cref="Permissions"/>). Los roles semilla
/// (<see cref="SystemRoles"/>) se crean solos y no se eliminan; la clínica puede crear los suyos. <see cref="Code"/> viaja en el JWT.
/// </summary>
[Table("roles")]
public class Role
{
    public Guid Id { get; set; }
    /// <summary>Código estable (ROLE_ADMIN, ROLE_VETERINARIAN… o ROLE_X_… para los propios de la clínica).</summary>
    public string Code { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    /// <summary>Rol semilla del sistema: no se elimina ni cambia de código.</summary>
    public bool IsSystem { get; set; }
    /// <summary>Códigos de permiso. Null en un rol semilla recién migrado: el seeder le pone los de fábrica.</summary>
    public List<string>? Permissions { get; set; }
}

public static class RolePermissions
{
    /// <summary>Permisos efectivos de un usuario: unión de sus roles; el administrador siempre tiene todos.</summary>
    public static IReadOnlyList<string> Effective(IEnumerable<Role> roles)
    {
        List<Role> list = roles.ToList();
        if (list.Any(r => SystemRoles.IsAdmin(r.Code)))
            return Permissions.All.Select(p => p.Code).ToList();
        return list.SelectMany(r => r.Permissions ?? []).Where(Permissions.Exists).Distinct().Order(StringComparer.Ordinal).ToList();
    }
}

[Table("users")]
public class User
{
    public Guid Id { get; set; }
    /// <summary>Correo con el que entra: normalizado (trim + minúsculas) y único en la empresa.</summary>
    public string Email { get; set; } = null!;
    public string Password { get; set; } = null!;
    public ICollection<Role> Roles { get; set; } = new HashSet<Role>();
    public Guid EmployeeId { get; set; }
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
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public string TokenHash { get; set; } = null!;
    /// <summary>Todas las rotaciones de un mismo inicio de sesión comparten familia.</summary>
    public Guid FamilyId { get; set; }
    /// <summary>Sucursal elegida en la sesión, para emitir el siguiente access token.</summary>
    public Guid? BranchId { get; set; }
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
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public string TokenHash { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
    /// <summary>Se invalida al pedir uno nuevo o al cambiar la contraseña.</summary>
    public DateTime? InvalidatedAt { get; set; }
    public string? RequestedIp { get; set; }
}
