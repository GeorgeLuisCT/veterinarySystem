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


public interface IPlatformTeamService
{
    Task<List<TeamMemberResponse>> ListAsync(CancellationToken ct = default);
    Task<TeamMemberResponse> CreateAsync(CreateTeamMemberRequest request, CancellationToken ct = default);
    Task<TeamMemberResponse> UpdateAsync(Guid actorId, Guid id, UpdateTeamMemberRequest request, CancellationToken ct = default);
    Task ResetPasswordAsync(Guid id, string? newPassword, CancellationToken ct = default);
    Task ResetTwoFactorAsync(Guid id, CancellationToken ct = default);

    Task<AdminMeResponse> GetMeAsync(Guid adminId, CancellationToken ct = default);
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

        string email = Emails.Normalize(request.Email);
        if (!Emails.IsValid(email))
            throw new ValidationFailedException("Correo inválido", [new FieldError("email", "Correo inválido")]);
        if (await _db.Admins.AnyAsync(a => a.Email == email, ct))
            throw new ConflictException("Ya existe un miembro del equipo con ese correo");

        var admin = new PlatformAdmin
        {
            Name = request.Name.Trim(),
            Email = email,
            PasswordHash = _hasher.Hash(request.Password!),
            Role = role,
            IsActive = true,
            CreatedAt = _clock.UtcNow,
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
        if (!admin.IsActive)
            await PlatformAuthService.RevokeAllAsync(_db, admin.Id, "user_disabled", ct);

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
        await PlatformAuthService.RevokeAllAsync(_db, admin.Id, "password_reset", ct);

        await _audit.LogAsync("admin.team_password_reset", "platform_admin", id.ToString(), null,
            $"Contraseña de {admin.Email} restablecida y sesiones cerradas", null, ct);
    }

    public async Task ResetTwoFactorAsync(Guid id, CancellationToken ct = default)
    {
        PlatformAdmin admin = await LoadAsync(id, ct);
        admin.TotpEnabled = false;
        admin.TotpSecret = null;
        // El 2FA es obligatorio: sin él, la próxima vez que entre deberá configurarlo de nuevo.
        admin.SessionsRevokedAt = PlatformTime.UtcNowSeconds();
        await _db.SaveChangesAsync(ct);
        await PlatformAuthService.RevokeAllAsync(_db, admin.Id, "2fa_reset", ct);

        await _audit.LogAsync("admin.team_2fa_reset", "platform_admin", id.ToString(), null,
            $"2FA de {admin.Email} reiniciado por un OWNER (deberá configurarlo al entrar)", null, ct);
    }

    // ---- Mi cuenta / 2FA ----

    public async Task<AdminMeResponse> GetMeAsync(Guid adminId, CancellationToken ct = default)
    {
        PlatformAdmin admin = await LoadAsync(adminId, ct);
        return new AdminMeResponse(admin.Id, admin.Name, admin.Email, admin.Role, admin.TotpEnabled, admin.LastLoginAt);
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
        if (!PasswordPolicy.IsValid(password))
            throw new ValidationFailedException(PasswordPolicy.Message, [new FieldError("password", PasswordPolicy.Message)]);
    }

    private static TeamMemberResponse Map(PlatformAdmin admin) => new(
        admin.Id, admin.Name, admin.Email, admin.Role, admin.IsActive, admin.TotpEnabled,
        admin.LastLoginAt, admin.CreatedAt);
}
