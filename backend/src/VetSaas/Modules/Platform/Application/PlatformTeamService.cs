using Microsoft.EntityFrameworkCore;
using VetSaas.Modules.Platform.Domain;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Security;
using VetSaas.Shared.Infrastructure.Time;

namespace VetSaas.Modules.Platform.Application;

public sealed record TeamMemberResponse(
    Guid Id,
    string Name,
    string Email,
    PlatformRole Role,
    bool IsEnabled,
    bool TotpEnabled,
    DateTime? LastLoginAt,
    DateTime CreatedAt);

public sealed record CreateTeamMemberRequest(string? Name, string? Email, string? Password, string? Role);
public sealed record UpdateTeamMemberRequest(string? Name, string? Role, bool? IsEnabled);
public sealed record ResetTeamPasswordRequest(string? NewPassword);

public sealed record AdminMeResponse(
    Guid Id,
    string Name,
    string Email,
    PlatformRole Role,
    bool TotpEnabled,
    DateTime? LastLoginAt);

public sealed record TwoFactorSetupResponse(string Secret, string OtpAuthUri);
public sealed record TwoFactorCodeRequest(string? Code);

public interface IPlatformTeamService
{
    Task<List<TeamMemberResponse>> ListAsync(CancellationToken ct = default);
    Task<TeamMemberResponse> CreateAsync(CreateTeamMemberRequest request, CancellationToken ct = default);
    Task<TeamMemberResponse> UpdateAsync(Guid actorId, Guid id, UpdateTeamMemberRequest request, CancellationToken ct = default);
    Task ResetPasswordAsync(Guid id, string? newPassword, CancellationToken ct = default);
    Task ResetTwoFactorAsync(Guid id, CancellationToken ct = default);

    Task<AdminMeResponse> GetMeAsync(Guid adminId, CancellationToken ct = default);
    Task<TwoFactorSetupResponse> BeginTwoFactorAsync(Guid adminId, CancellationToken ct = default);
    Task EnableTwoFactorAsync(Guid adminId, string? code, CancellationToken ct = default);
    Task DisableTwoFactorAsync(Guid adminId, string? code, CancellationToken ct = default);
}

public sealed class PlatformTeamService : IPlatformTeamService
{
    private readonly PlatformDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IPlatformAuditService _audit;
    private readonly TotpService _totp;
    private readonly IClock _clock;

    public PlatformTeamService(PlatformDbContext db, IPasswordHasher hasher, IPlatformAuditService audit,
        TotpService totp, IClock clock)
    {
        _db = db;
        _hasher = hasher;
        _audit = audit;
        _totp = totp;
        _clock = clock;
    }

    public async Task<List<TeamMemberResponse>> ListAsync(CancellationToken ct = default) =>
        (await _db.Admins.AsNoTracking().OrderBy(a => a.Name).ToListAsync(ct)).Select(Map).ToList();

    public async Task<TeamMemberResponse> CreateAsync(CreateTeamMemberRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new BadRequestException("El nombre es obligatorio");
        ValidatePassword(request.Password);
        PlatformRole role = ParseRole(request.Role);

        string email = (request.Email ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            throw new BadRequestException("Correo inválido");
        if (await _db.Admins.AnyAsync(a => a.Email == email, ct))
            throw new BusinessRuleException("Ya existe un miembro del equipo con ese correo");

        var admin = new PlatformAdmin
        {
            Name = request.Name.Trim(),
            Email = email,
            PasswordHash = _hasher.Hash(request.Password!),
            Role = role,
            IsActive = true,
            CreatedAt = _clock.Now,
        };
        _db.Admins.Add(admin);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync("admin.team_create", "platform_admin", admin.Id.ToString(), null,
            $"Miembro del equipo {email} creado ({role})", new { role = role.ToString() }, ct);
        return Map(admin);
    }

    public async Task<TeamMemberResponse> UpdateAsync(Guid actorId, Guid id, UpdateTeamMemberRequest request,
        CancellationToken ct = default)
    {
        PlatformAdmin admin = await LoadAsync(id, ct);
        PlatformRole? nextRole = request.Role is not null ? ParseRole(request.Role) : null;
        bool demotes = nextRole is not null && nextRole != PlatformRole.OWNER && admin.Role == PlatformRole.OWNER;
        bool disables = request.IsEnabled == false && admin.IsActive;

        if (id == actorId && (demotes || disables))
            throw new BusinessRuleException("No puedes quitarte tu propio acceso ni tu rol de OWNER");
        if ((demotes || (disables && admin.Role == PlatformRole.OWNER)) && !await HasAnotherActiveOwnerAsync(id, ct))
            throw new BusinessRuleException("Debe quedar al menos un OWNER habilitado");

        var before = new { name = admin.Name, role = admin.Role.ToString(), isEnabled = admin.IsActive };

        if (request.Name is not null)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
                throw new BadRequestException("El nombre no puede estar vacío");
            admin.Name = request.Name.Trim();
        }
        if (nextRole is not null)
            admin.Role = nextRole.Value;
        if (request.IsEnabled is not null)
            admin.IsActive = request.IsEnabled.Value;

        if (!admin.IsActive)
            admin.SessionsRevokedAt = PlatformTime.UtcNowSeconds();

        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync("admin.team_update", "platform_admin", id.ToString(), null,
            $"Miembro {admin.Email} actualizado",
            new { before, after = new { name = admin.Name, role = admin.Role.ToString(), isEnabled = admin.IsActive } }, ct);
        return Map(admin);
    }

    public async Task ResetPasswordAsync(Guid id, string? newPassword, CancellationToken ct = default)
    {
        ValidatePassword(newPassword);
        PlatformAdmin admin = await LoadAsync(id, ct);
        admin.PasswordHash = _hasher.Hash(newPassword!);
        admin.SessionsRevokedAt = PlatformTime.UtcNowSeconds();
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync("admin.team_password_reset", "platform_admin", id.ToString(), null,
            $"Contraseña de {admin.Email} restablecida y sesiones cerradas", null, ct);
    }

    public async Task ResetTwoFactorAsync(Guid id, CancellationToken ct = default)
    {
        PlatformAdmin admin = await LoadAsync(id, ct);
        admin.TotpEnabled = false;
        admin.TotpSecret = null;
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync("admin.team_2fa_reset", "platform_admin", id.ToString(), null,
            $"2FA de {admin.Email} desactivado por un OWNER", null, ct);
    }

    // ---- Mi cuenta / 2FA ----

    public async Task<AdminMeResponse> GetMeAsync(Guid adminId, CancellationToken ct = default)
    {
        PlatformAdmin admin = await LoadAsync(adminId, ct);
        return new AdminMeResponse(admin.Id, admin.Name, admin.Email, admin.Role, admin.TotpEnabled, admin.LastLoginAt);
    }

    public async Task<TwoFactorSetupResponse> BeginTwoFactorAsync(Guid adminId, CancellationToken ct = default)
    {
        PlatformAdmin admin = await LoadAsync(adminId, ct);
        if (admin.TotpEnabled)
            throw new BusinessRuleException("El 2FA ya está activo. Desactívalo primero para reconfigurarlo");

        string secret = TotpService.GenerateSecret();
        // Pendiente: el secreto cifrado se guarda pero no exige código hasta confirmarlo en /enable.
        admin.TotpSecret = _totp.Protect(secret);
        await _db.SaveChangesAsync(ct);
        return new TwoFactorSetupResponse(secret, TotpService.BuildUri(admin.Email, secret));
    }

    public async Task EnableTwoFactorAsync(Guid adminId, string? code, CancellationToken ct = default)
    {
        PlatformAdmin admin = await LoadAsync(adminId, ct);
        if (admin.TotpEnabled)
            throw new BusinessRuleException("El 2FA ya está activo");
        if (admin.TotpSecret is null)
            throw new BusinessRuleException("Inicia la configuración del 2FA primero");
        if (!TotpService.Verify(_totp.Unprotect(admin.TotpSecret), code))
            throw new BadRequestException("Código incorrecto. Verifica la hora de tu teléfono e intenta de nuevo");

        admin.TotpEnabled = true;
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync("admin.2fa_enable", "platform_admin", adminId.ToString(), null,
            $"{admin.Email} activó el 2FA", null, ct);
    }

    public async Task DisableTwoFactorAsync(Guid adminId, string? code, CancellationToken ct = default)
    {
        PlatformAdmin admin = await LoadAsync(adminId, ct);
        if (!admin.TotpEnabled || admin.TotpSecret is null)
            throw new BusinessRuleException("El 2FA no está activo");
        if (!TotpService.Verify(_totp.Unprotect(admin.TotpSecret), code))
            throw new BadRequestException("Código incorrecto");

        admin.TotpEnabled = false;
        admin.TotpSecret = null;
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync("admin.2fa_disable", "platform_admin", adminId.ToString(), null,
            $"{admin.Email} desactivó el 2FA", null, ct);
    }

    // ---- Helpers ----

    private async Task<PlatformAdmin> LoadAsync(Guid id, CancellationToken ct) =>
        await _db.Admins.FirstOrDefaultAsync(a => a.Id == id, ct)
        ?? throw new NotFoundException("Miembro no encontrado");

    private Task<bool> HasAnotherActiveOwnerAsync(Guid exceptId, CancellationToken ct) =>
        _db.Admins.AnyAsync(a => a.IsActive && a.Role == PlatformRole.OWNER && a.Id != exceptId, ct);

    private static PlatformRole ParseRole(string? raw) =>
        Enum.TryParse(raw?.Trim(), true, out PlatformRole role)
            ? role
            : throw new BadRequestException("Rol inválido (OWNER | SUPPORT)");

    private static void ValidatePassword(string? password)
    {
        if (password is null || password.Length < 10 || !password.Any(char.IsUpper) || !password.Any(char.IsDigit))
            throw new BadRequestException("La contraseña debe tener al menos 10 caracteres, una mayúscula y un número");
    }

    private static TeamMemberResponse Map(PlatformAdmin admin) => new(
        admin.Id, admin.Name, admin.Email, admin.Role, admin.IsActive, admin.TotpEnabled,
        admin.LastLoginAt, admin.CreatedAt);
}
