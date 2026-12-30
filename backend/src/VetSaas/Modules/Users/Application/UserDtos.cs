using FluentValidation;
using VetSaas.Modules.Branches.Application;
using VetSaas.Modules.Users.Domain;
using VetSaas.Shared.Infrastructure.Security;

namespace VetSaas.Modules.Users.Application;

// ---- Autenticación (ADR 0003 §1). La empresa nunca va en el cuerpo: sale de la URL y llega en X-Tenant. ----

public sealed record LoginRequest(string? Email, string? Password);

/// <summary>
/// Sesión emitida: access token JWT (15 min) y refresh token opaco (30 días, rotativo). Si el usuario trabaja en varias
/// sucursales, <see cref="Branches"/> trae la lista para elegir (select-branch); si no, viene vacía.
/// </summary>
public sealed record AuthResponse(
    string AccessToken,
    string RefreshToken,
    int ExpiresIn,
    IReadOnlyList<BranchResponse> Branches,
    string TokenType = "Bearer");

public sealed record RefreshRequest(string? RefreshToken);

public sealed record LogoutRequest(string? RefreshToken);

public sealed record SelectBranchRequest(Guid? BranchId, string? RefreshToken);

public sealed record ChangePasswordRequest(string? CurrentPassword, string? NewPassword, string? RefreshToken);

public sealed class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
{
    public ChangePasswordRequestValidator()
    {
        RuleFor(r => r.CurrentPassword).NotEmpty().WithMessage("Ingresa tu contraseña actual");
        RuleFor(r => r.NewPassword).Must(PasswordPolicy.IsValid).WithMessage(PasswordPolicy.Message);
    }
}

public sealed record ForgotPasswordRequest(string? Email);

public sealed record ResetPasswordRequest(string? Token, string? NewPassword);

public sealed class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
{
    public ResetPasswordRequestValidator()
    {
        RuleFor(r => r.Token).NotEmpty().WithMessage("El enlace de recuperación no es válido");
        RuleFor(r => r.NewPassword).Must(PasswordPolicy.IsValid).WithMessage(PasswordPolicy.Message);
    }
}

// ---- Gestión de usuarios ----

public sealed record RegisterRequest(string? Email, string? Password, HashSet<string>? Roles, Guid? EmployeeId);

public sealed class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(r => r.Email).Must(e => Emails.IsValid(Emails.Normalize(e)))
            .WithMessage("Ingresa un correo electrónico válido");
        RuleFor(r => r.Password).Must(PasswordPolicy.IsValid).WithMessage(PasswordPolicy.Message);
        RuleFor(r => r.Roles).NotEmpty().WithMessage("Debes seleccionar al menos un rol");
        RuleFor(r => r.EmployeeId).NotNull().WithMessage("El empleado es obligatorio");
    }
}

/// <summary>Cambio del correo de acceso de un usuario (lo hace un administrador).</summary>
public sealed record UserEmailUpdateRequest(string? Email);

public sealed class UserEmailUpdateRequestValidator : AbstractValidator<UserEmailUpdateRequest>
{
    public UserEmailUpdateRequestValidator() =>
        RuleFor(r => r.Email).Must(e => Emails.IsValid(Emails.Normalize(e)))
            .WithMessage("Ingresa un correo electrónico válido");
}

public sealed record UserStatusUpdateRequest(bool? Active);

public sealed class UserStatusUpdateRequestValidator : AbstractValidator<UserStatusUpdateRequest>
{
    public UserStatusUpdateRequestValidator() =>
        RuleFor(r => r.Active).NotNull().WithMessage("El estado es obligatorio");
}

public sealed record UserSummaryResponse(
    Guid UserId,
    string LoginEmail,
    int CantRoles,
    string FullName,
    string Email,
    string? PhoneNumber,
    string Burden,
    string? BranchNames,
    bool Active);

public sealed record UserDetailResponse(
    Guid UserId,
    string LoginEmail,
    bool Active,
    IReadOnlyCollection<string> Roles,
    Guid EmployeeId,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    string Burden,
    IReadOnlyCollection<BranchResponse> Branches);

public sealed record UserInfoResponse(
    Guid UserId,
    string LoginEmail,
    IReadOnlyCollection<string> Roles,
    /// <summary>Permisos efectivos (unión de los roles): el frontend oculta lo que no puede usar.</summary>
    IReadOnlyCollection<string> Permissions,
    BranchResponse SelectedBranch,
    Guid EmployeeId,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber,
    string Burden,
    IReadOnlyCollection<BranchResponse> Branches,
    /// <summary>Correo del superadmin en una sesión de soporte; null en una sesión normal.</summary>
    string? ImpersonatedBy);

/// <summary>Reemplaza los roles de un usuario (por código).</summary>
public sealed record UserRolesUpdateRequest(HashSet<string>? Roles);

public sealed class UserRolesUpdateRequestValidator : AbstractValidator<UserRolesUpdateRequest>
{
    public UserRolesUpdateRequestValidator() =>
        RuleFor(r => r.Roles).NotEmpty().WithMessage("Debes seleccionar al menos un rol");
}
