using Microsoft.EntityFrameworkCore;
using VetSaas.Modules.Notifications;
using VetSaas.Modules.Platform.Domain;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Security;

namespace VetSaas.Modules.Platform.Application;

public sealed record PlatformLoginRequest(string? Email, string? Password, string? Code = null);

public sealed record PlatformAdminProfile(Guid Id, string Name, string Email, PlatformRole Role, bool TotpEnabled);

/// <summary>
/// Resultado del login del superadmin. Con 2FA activo trae la sesión; si todavía no configuró el 2FA (obligatorio),
/// no hay sesión: <see cref="TwoFactorSetupRequired"/> y un <see cref="SetupToken"/> de 10 minutos para configurarlo.
/// </summary>
public sealed record PlatformLoginResponse(
    string? AccessToken,
    string? RefreshToken,
    int? ExpiresIn,
    PlatformAdminProfile? Admin,
    bool TwoFactorSetupRequired = false,
    string? SetupToken = null,
    string TokenType = "Bearer");

public sealed record PlatformTwoFactorSetupRequest(string? SetupToken);
public sealed record PlatformTwoFactorActivateRequest(string? SetupToken, string? Code);
public sealed record TwoFactorSetupResponse(string Secret, string OtpAuthUri);
public sealed record PlatformRefreshRequest(string? RefreshToken);
public sealed record PlatformForgotPasswordRequest(string? Email);
public sealed record PlatformResetPasswordRequest(string? Token, string? NewPassword);
public sealed record PlatformChangePasswordRequest(string? CurrentPassword, string? NewPassword, string? RefreshToken);

/// <summary>
/// Sesión del superadministrador (ADR 0003 §1): correo + contraseña + 2FA TOTP <b>obligatorio</b>, access token de 15 minutos,
/// refresh opaco rotativo con detección de reuso y recuperación de contraseña por correo (el TOTP se sigue pidiendo).
/// </summary>
public interface IPlatformAuthService
{
    Task<PlatformLoginResponse> LoginAsync(PlatformLoginRequest request, CancellationToken ct = default);
    Task<TwoFactorSetupResponse> BeginTwoFactorSetupAsync(PlatformTwoFactorSetupRequest request, CancellationToken ct = default);
    Task<PlatformLoginResponse> ActivateTwoFactorAsync(PlatformTwoFactorActivateRequest request, CancellationToken ct = default);
    Task<PlatformLoginResponse> RefreshAsync(PlatformRefreshRequest request, CancellationToken ct = default);
    Task LogoutAsync(PlatformRefreshRequest request, CancellationToken ct = default);
    Task ChangePasswordAsync(Guid adminId, PlatformChangePasswordRequest request, CancellationToken ct = default);
    Task ForgotPasswordAsync(PlatformForgotPasswordRequest request, CancellationToken ct = default);
    Task ResetPasswordAsync(PlatformResetPasswordRequest request, CancellationToken ct = default);
}

public sealed class PlatformAuthService : IPlatformAuthService
{
    public const string ForgotPasswordMessage =
        "Si el correo pertenece al equipo de la plataforma, te enviamos un enlace para restablecer la contraseña.";

    private static readonly TimeSpan LoginWindow = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan ForgotWindow = TimeSpan.FromHours(1);
    private static readonly TimeSpan ResetTokenLifetime = TimeSpan.FromMinutes(60);

    private readonly PlatformDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtService _jwt;
    private readonly JwtOptions _jwtOptions;
    private readonly TotpService _totp;
    private readonly AttemptLimiter _limiter;
    private readonly IPlatformAuditService _audit;
    private readonly IEmailSender _email;
    private readonly AppLinks _links;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<PlatformAuthService> _logger;

    public PlatformAuthService(PlatformDbContext db, IPasswordHasher hasher, IJwtService jwt, JwtOptions jwtOptions,
        TotpService totp, AttemptLimiter limiter, IPlatformAuditService audit, IEmailSender email, AppLinks links,
        IHttpContextAccessor http, ILogger<PlatformAuthService> logger)
    {
        _db = db;
        _hasher = hasher;
        _jwt = jwt;
        _jwtOptions = jwtOptions;
        _totp = totp;
        _limiter = limiter;
        _audit = audit;
        _email = email;
        _links = links;
        _http = http;
        _logger = logger;
    }

    private string Ip => _http.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    public async Task<PlatformLoginResponse> LoginAsync(PlatformLoginRequest request, CancellationToken ct = default)
    {
        string email = Emails.Normalize(request.Email);
        _limiter.Check($"platform-login-ip:{Ip}", 30, LoginWindow);
        string emailKey = $"platform-login-email:{email}";
        if (email.Length > 0) _limiter.Check(emailKey, 10, LoginWindow);

        string password = request.Password ?? "";
        PlatformAdmin? admin = email.Length == 0 ? null : await _db.Admins.FirstOrDefaultAsync(a => a.Email == email, ct);
        if (admin is null)
        {
            _hasher.VerifyDummy(password);
            throw new InvalidCredentialsException();
        }
        if (!_hasher.Verify(password, admin.PasswordHash))
            throw new InvalidCredentialsException();
        if (_hasher.NeedsRehash(admin.PasswordHash))
        {
            // Hash del esquema anterior (BCrypt directo): se vuelve a guardar con el esquema vigente.
            admin.PasswordHash = _hasher.Hash(password);
            await _db.SaveChangesAsync(ct);
        }
        if (!admin.IsActive)
            throw new CodedException(StatusCodes.Status403Forbidden, ErrorCodes.UserDisabled,
                "Tu cuenta del equipo de plataforma está desactivada");

        // 2FA obligatorio: sin configurar todavía, solo se entrega un token para configurarlo.
        if (!admin.TotpEnabled || admin.TotpSecret is null)
            return new PlatformLoginResponse(null, null, null, null, TwoFactorSetupRequired: true,
                SetupToken: _jwt.CreateTwoFactorSetupToken(admin.Id));

        if (string.IsNullOrWhiteSpace(request.Code))
            throw new CodedException(StatusCodes.Status401Unauthorized, ErrorCodes.TwoFactorRequired,
                "Ingresa el código de verificación en dos pasos");
        if (!TotpService.Verify(_totp.Unprotect(admin.TotpSecret), request.Code))
            throw new CodedException(StatusCodes.Status401Unauthorized, ErrorCodes.TwoFactorInvalid,
                "El código de verificación no es correcto");

        _limiter.Reset(emailKey);
        return await StartSessionAsync(admin, "platform.login", ct);
    }

    public async Task<TwoFactorSetupResponse> BeginTwoFactorSetupAsync(PlatformTwoFactorSetupRequest request,
        CancellationToken ct = default)
    {
        PlatformAdmin admin = await RequireSetupAdminAsync(request.SetupToken, ct);
        string secret = TotpService.GenerateSecret();
        // Queda pendiente: el secreto cifrado se guarda, pero vale recién al confirmar un código en /2fa/activate.
        admin.TotpSecret = _totp.Protect(secret);
        await _db.SaveChangesAsync(ct);
        return new TwoFactorSetupResponse(secret, TotpService.BuildUri(admin.Email, secret));
    }

    public async Task<PlatformLoginResponse> ActivateTwoFactorAsync(PlatformTwoFactorActivateRequest request,
        CancellationToken ct = default)
    {
        _limiter.Check($"platform-2fa-ip:{Ip}", 30, LoginWindow);
        PlatformAdmin admin = await RequireSetupAdminAsync(request.SetupToken, ct);
        if (admin.TotpSecret is null)
            throw new BusinessRuleException("Primero genera el código QR de configuración");
        if (!TotpService.Verify(_totp.Unprotect(admin.TotpSecret), request.Code))
            throw new ValidationFailedException("El código no es correcto. Verifica la hora de tu teléfono e intenta de nuevo",
                [new FieldError("code", "El código no es correcto")]);

        admin.TotpEnabled = true;
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsAsync(admin.Id, admin.Email, "admin.2fa_enable", "platform_admin", admin.Id.ToString(), null,
            $"{admin.Email} configuró el 2FA", null, ct);
        return await StartSessionAsync(admin, "platform.login", ct);
    }

    public async Task<PlatformLoginResponse> RefreshAsync(PlatformRefreshRequest request, CancellationToken ct = default)
    {
        PlatformRefreshToken current = await RotateAsync(request.RefreshToken, null, ct);
        PlatformAdmin admin = await _db.Admins.FirstAsync(a => a.Id == current.AdminId, ct);

        bool revokedByPanel = admin.SessionsRevokedAt is { } revokedAt
                              && current.CreatedAt < DateTime.SpecifyKind(revokedAt, DateTimeKind.Utc);
        if (!admin.IsActive || !admin.TotpEnabled || revokedByPanel)
        {
            await RevokeFamilyAsync(current.FamilyId, "sessions_revoked", ct);
            throw new CodedException(StatusCodes.Status401Unauthorized, ErrorCodes.SessionRevoked,
                "Tu sesión fue cerrada. Vuelve a iniciar sesión");
        }

        PlatformRefreshToken next = NewRefreshToken(admin.Id, current.FamilyId, out string raw);
        _db.RefreshTokens.Add(next);
        await _db.SaveChangesAsync(ct);
        SignedToken access = _jwt.CreatePlatformToken(admin.Id, admin.Email, admin.Role);
        return new PlatformLoginResponse(access.Token, raw, access.ExpiresIn, Profile(admin));
    }

    public async Task LogoutAsync(PlatformRefreshRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken)) return;
        string hash = OpaqueToken.Hash(request.RefreshToken.Trim());
        Guid? family = await _db.RefreshTokens.Where(t => t.TokenHash == hash).Select(t => (Guid?)t.FamilyId)
            .FirstOrDefaultAsync(ct);
        if (family is not null) await RevokeFamilyAsync(family.Value, "logout", ct);
    }

    public async Task ChangePasswordAsync(Guid adminId, PlatformChangePasswordRequest request, CancellationToken ct = default)
    {
        _limiter.Check($"platform-change-password:{adminId}", 10, LoginWindow);
        if (!PasswordPolicy.IsValid(request.NewPassword))
            throw new ValidationFailedException(PasswordPolicy.Message, [new FieldError("newPassword", PasswordPolicy.Message)]);

        PlatformAdmin admin = await _db.Admins.FirstOrDefaultAsync(a => a.Id == adminId, ct) ?? throw new UnauthorizedException();
        if (!_hasher.Verify(request.CurrentPassword ?? "", admin.PasswordHash))
            throw new ValidationFailedException("La contraseña actual no es correcta",
                [new FieldError("currentPassword", "La contraseña actual no es correcta")]);

        Guid? keepFamily = null;
        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            string hash = OpaqueToken.Hash(request.RefreshToken.Trim());
            keepFamily = await _db.RefreshTokens
                .Where(t => t.TokenHash == hash && t.AdminId == adminId && t.RevokedAt == null)
                .Select(t => (Guid?)t.FamilyId).FirstOrDefaultAsync(ct);
        }

        DateTime now = DateTime.UtcNow;
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        admin.PasswordHash = _hasher.Hash(request.NewPassword!);
        await _db.SaveChangesAsync(ct);
        await _db.RefreshTokens
            .Where(t => t.AdminId == adminId && t.RevokedAt == null && (keepFamily == null || t.FamilyId != keepFamily))
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now).SetProperty(t => t.RevokedReason, "password_changed"), ct);
        await InvalidateResetTokensAsync(adminId, now, ct);
        await _email.EnqueueAsync(_db, EmailTemplates.PasswordChangedKind, admin.Email, admin.Name,
            EmailTemplates.PasswordChanged(admin.Name, "el panel de la plataforma"), null, ct);
        await transaction.CommitAsync(ct);
        _email.Wake();
        await _audit.LogAsAsync(admin.Id, admin.Email, "admin.password_change", "platform_admin", admin.Id.ToString(), null,
            $"{admin.Email} cambió su contraseña", null, ct);
    }

    public async Task ForgotPasswordAsync(PlatformForgotPasswordRequest request, CancellationToken ct = default)
    {
        string email = Emails.Normalize(request.Email);
        _limiter.Check($"platform-forgot-ip:{Ip}", 20, ForgotWindow);
        if (email.Length > 0) _limiter.Check($"platform-forgot-email:{email}", 5, ForgotWindow);
        if (email.Length == 0) return;

        PlatformAdmin? admin = await _db.Admins.AsNoTracking().FirstOrDefaultAsync(a => a.Email == email, ct);
        if (admin is null || !admin.IsActive) return;

        string raw = OpaqueToken.New();
        string? link = _links.AdminResetPassword(raw);
        if (link is null)
        {
            _logger.LogError("Falta App:AdminBaseUrl: no se puede generar el enlace de recuperación del superadmin");
            return;
        }

        DateTime now = DateTime.UtcNow;
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        await InvalidateResetTokensAsync(admin.Id, now, ct);
        _db.PasswordResetTokens.Add(new PlatformPasswordResetToken
        {
            AdminId = admin.Id,
            TokenHash = OpaqueToken.Hash(raw),
            CreatedAt = now,
            ExpiresAt = now + ResetTokenLifetime,
            RequestedIp = Ip,
        });
        await _db.SaveChangesAsync(ct);
        await _email.EnqueueAsync(_db, EmailTemplates.PasswordResetKind, admin.Email, admin.Name,
            EmailTemplates.PasswordReset(admin.Name, "el panel de la plataforma", link, (int)ResetTokenLifetime.TotalMinutes),
            null, ct);
        await transaction.CommitAsync(ct);
        _email.Wake();
    }

    public async Task ResetPasswordAsync(PlatformResetPasswordRequest request, CancellationToken ct = default)
    {
        _limiter.Check($"platform-reset-ip:{Ip}", 20, ForgotWindow);
        const string invalidLink = "El enlace de recuperación no es válido o ya venció. Pide uno nuevo";
        if (string.IsNullOrWhiteSpace(request.Token)) throw new TokenInvalidException(invalidLink);
        if (!PasswordPolicy.IsValid(request.NewPassword))
            throw new ValidationFailedException(PasswordPolicy.Message, [new FieldError("newPassword", PasswordPolicy.Message)]);

        string hash = OpaqueToken.Hash(request.Token.Trim());
        DateTime now = DateTime.UtcNow;
        PlatformPasswordResetToken? token = await _db.PasswordResetTokens.AsNoTracking()
            .FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (token is null || token.UsedAt is not null || token.InvalidatedAt is not null || token.ExpiresAt <= now)
            throw new TokenInvalidException(invalidLink);
        PlatformAdmin admin = await _db.Admins.FirstAsync(a => a.Id == token.AdminId, ct);
        if (!admin.IsActive) throw new TokenInvalidException(invalidLink);

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        int claimed = await _db.PasswordResetTokens
            .Where(t => t.Id == token.Id && t.UsedAt == null && t.InvalidatedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, now), ct);
        if (claimed == 0) throw new TokenInvalidException(invalidLink);

        admin.PasswordHash = _hasher.Hash(request.NewPassword!);
        // Los access tokens emitidos antes dejan de valer en el panel (nbf < SessionsRevokedAt).
        admin.SessionsRevokedAt = PlatformTime.UtcNowSeconds();
        await _db.SaveChangesAsync(ct);
        await InvalidateResetTokensAsync(admin.Id, now, ct);
        await _db.RefreshTokens.Where(t => t.AdminId == admin.Id && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now).SetProperty(t => t.RevokedReason, "password_reset"), ct);
        await _email.EnqueueAsync(_db, EmailTemplates.PasswordChangedKind, admin.Email, admin.Name,
            EmailTemplates.PasswordChanged(admin.Name, "el panel de la plataforma"), null, ct);
        await transaction.CommitAsync(ct);
        _email.Wake();
        _limiter.Reset($"platform-login-email:{admin.Email}");
        await _audit.LogAsAsync(admin.Id, admin.Email, "admin.password_reset", "platform_admin", admin.Id.ToString(), null,
            $"{admin.Email} recuperó su contraseña por correo", null, ct);
    }

    // ---- apoyo ----

    private async Task<PlatformLoginResponse> StartSessionAsync(PlatformAdmin admin, string auditAction, CancellationToken ct)
    {
        admin.LastLoginAt = PlatformTime.UtcNow();
        PlatformRefreshToken refresh = NewRefreshToken(admin.Id, Guid.CreateVersion7(), out string raw);
        _db.RefreshTokens.Add(refresh);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsAsync(admin.Id, admin.Email, auditAction, "platform_admin", admin.Id.ToString(), null,
            $"Inicio de sesión en plataforma de {admin.Email}", new { twoFactor = true }, ct);
        SignedToken access = _jwt.CreatePlatformToken(admin.Id, admin.Email, admin.Role);
        return new PlatformLoginResponse(access.Token, raw, access.ExpiresIn, Profile(admin));
    }

    private async Task<PlatformAdmin> RequireSetupAdminAsync(string? setupToken, CancellationToken ct)
    {
        Guid adminId = _jwt.ReadTwoFactorSetupToken(setupToken)
                       ?? throw new TokenInvalidException("La configuración del 2FA venció. Vuelve a iniciar sesión");
        PlatformAdmin admin = await _db.Admins.FirstOrDefaultAsync(a => a.Id == adminId, ct)
                              ?? throw new TokenInvalidException("La configuración del 2FA venció. Vuelve a iniciar sesión");
        if (!admin.IsActive)
            throw new CodedException(StatusCodes.Status403Forbidden, ErrorCodes.UserDisabled,
                "Tu cuenta del equipo de plataforma está desactivada");
        if (admin.TotpEnabled)
            throw new BusinessRuleException("El 2FA ya está configurado. Inicia sesión con tu código");
        return admin;
    }

    private async Task<PlatformRefreshToken> RotateAsync(string? rawToken, Guid? expectedAdminId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
            throw new TokenInvalidException("La sesión venció. Vuelve a iniciar sesión");
        string hash = OpaqueToken.Hash(rawToken.Trim());
        PlatformRefreshToken? token = await _db.RefreshTokens.AsNoTracking().FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (token is null || (expectedAdminId is not null && token.AdminId != expectedAdminId))
            throw new TokenInvalidException("La sesión venció. Vuelve a iniciar sesión");

        DateTime now = DateTime.UtcNow;
        if (token.RevokedAt is not null)
        {
            await RevokeFamilyAsync(token.FamilyId, "reuse", ct);
            _logger.LogWarning("Reuso de refresh token de plataforma (admin {AdminId}): se revocó la familia", token.AdminId);
            throw new TokenInvalidException("La sesión se cerró por seguridad. Vuelve a iniciar sesión");
        }
        if (token.ExpiresAt <= now)
            throw new TokenInvalidException("La sesión venció. Vuelve a iniciar sesión");

        int updated = await _db.RefreshTokens.Where(t => t.Id == token.Id && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now).SetProperty(t => t.RevokedReason, "rotated"), ct);
        if (updated == 0)
        {
            await RevokeFamilyAsync(token.FamilyId, "reuse", ct);
            throw new TokenInvalidException("La sesión se cerró por seguridad. Vuelve a iniciar sesión");
        }
        return token;
    }

    private PlatformRefreshToken NewRefreshToken(Guid adminId, Guid familyId, out string raw)
    {
        raw = OpaqueToken.New();
        DateTime now = DateTime.UtcNow;
        return new PlatformRefreshToken
        {
            AdminId = adminId,
            TokenHash = OpaqueToken.Hash(raw),
            FamilyId = familyId,
            CreatedAt = now,
            ExpiresAt = now + _jwtOptions.RefreshTokenLifetime,
            CreatedByIp = Ip,
        };
    }

    private Task RevokeFamilyAsync(Guid familyId, string reason, CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        return _db.RefreshTokens.Where(t => t.FamilyId == familyId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now).SetProperty(t => t.RevokedReason, reason), ct);
    }

    private Task InvalidateResetTokensAsync(Guid adminId, DateTime now, CancellationToken ct) =>
        _db.PasswordResetTokens.Where(t => t.AdminId == adminId && t.UsedAt == null && t.InvalidatedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.InvalidatedAt, now), ct);

    private static PlatformAdminProfile Profile(PlatformAdmin admin) =>
        new(admin.Id, admin.Name, admin.Email, admin.Role, admin.TotpEnabled);

    /// <summary>Cierra todas las sesiones (refresh) de un superadmin: al deshabilitarlo o al restablecerle la contraseña.</summary>
    public static Task RevokeAllAsync(PlatformDbContext db, Guid adminId, string reason, CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        return db.RefreshTokens.Where(t => t.AdminId == adminId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now).SetProperty(t => t.RevokedReason, reason), ct);
    }
}
