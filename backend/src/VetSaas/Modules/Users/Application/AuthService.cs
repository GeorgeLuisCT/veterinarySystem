using VetSaas.Modules.Audit;
using Microsoft.EntityFrameworkCore;
using VetSaas.Modules.Branches.Application;
using VetSaas.Modules.Notifications;
using VetSaas.Modules.Users.Domain;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Security;
using VetSaas.Shared.Infrastructure.Tenancy;

namespace VetSaas.Modules.Users.Application;

/// <summary>
/// Inicio de sesión de los usuarios de una clínica (ADR 0003 §1): correo + contraseña, access token de 15 minutos,
/// refresh token opaco rotativo por familia con detección de reuso, cambio y recuperación de contraseña.
/// La empresa sale de la cabecera <c>X-Tenant</c> (la URL, ADR 0002), nunca del cuerpo.
/// </summary>
public interface IAuthService
{
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct = default);
    Task LogoutAsync(LogoutRequest request, CancellationToken ct = default);
    Task<AuthResponse> SelectBranchAsync(SelectBranchRequest request, CancellationToken ct = default);
    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct = default);
    Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct = default);
    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default);
}

public sealed class AuthService : IAuthService
{
    public const string ForgotPasswordMessage =
        "Si el correo está registrado en esta clínica, te enviamos un enlace para restablecer la contraseña.";

    private static readonly TimeSpan LoginWindow = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan ForgotWindow = TimeSpan.FromHours(1);
    private static readonly TimeSpan ResetTokenLifetime = TimeSpan.FromMinutes(60);

    private readonly TenantDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly ITenantRegistry _registry;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtService _jwt;
    private readonly JwtOptions _jwtOptions;
    private readonly ICurrentUser _currentUser;
    private readonly AttemptLimiter _limiter;
    private readonly IEmailSender _email;
    private readonly AppLinks _links;
    private readonly IHttpContextAccessor _http;
    private readonly ILogger<AuthService> _logger;
    private readonly IAuditLog _audit;

    private readonly IBranchScope _branchScope;

    public AuthService(TenantDbContext db, ITenantContext tenant, ITenantRegistry registry, IPasswordHasher hasher,
        IJwtService jwt, JwtOptions jwtOptions, ICurrentUser currentUser, AttemptLimiter limiter, IEmailSender email,
        AppLinks links, IHttpContextAccessor http, ILogger<AuthService> logger, IAuditLog audit, IBranchScope branchScope)
    {
        _branchScope = branchScope;
        _audit = audit;
        _db = db;
        _tenant = tenant;
        _registry = registry;
        _hasher = hasher;
        _jwt = jwt;
        _jwtOptions = jwtOptions;
        _currentUser = currentUser;
        _limiter = limiter;
        _email = email;
        _links = links;
        _http = http;
        _logger = logger;
    }

    private string Ip => _http.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    // ---------------------------------------------------------------- login

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        string email = Emails.Normalize(request.Email);
        string slug = HeaderTenant();

        // Cuentan todos los intentos (no solo los fallidos): 30 por IP y 10 por correo+empresa cada 15 minutos.
        _limiter.Check($"login-ip:{Ip}", 30, LoginWindow);
        string userKey = $"login-user:{slug}:{email}";
        if (email.Length > 0) _limiter.Check(userKey, 10, LoginWindow);

        string password = request.Password ?? "";
        TenantInfo? tenant = slug.Length > 0 ? await _registry.FindBySlugAsync(slug, ct) : null;
        if (tenant is null || email.Length == 0 || password.Length == 0 || tenant.Status == TenantStatus.PROVISIONING)
        {
            // Mismo tiempo y mismo mensaje que una contraseña equivocada: no se revela qué empresas o correos existen.
            _hasher.VerifyDummy(password);
            throw new InvalidCredentialsException();
        }
        _tenant.Use(tenant);

        User? user = await UserBundle().AsNoTracking().FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user is null)
        {
            _hasher.VerifyDummy(password);
            await _audit.WriteAsync(AuditEvents.LoginFailed, "user", null, $"Intento fallido con un correo no registrado: {email}",
                actor: new AuditActor(null, email), ct: ct);
            throw new InvalidCredentialsException();
        }
        if (!_hasher.Verify(password, user.Password))
        {
            await _audit.WriteAsync(AuditEvents.LoginFailed, "user", user.Id.ToString(), $"Contraseña incorrecta para {email}",
                actor: new AuditActor(user.Id, user.Email), ct: ct);
            throw new InvalidCredentialsException();
        }
        if (_hasher.NeedsRehash(user.Password))
        {
            // Hash del esquema anterior (BCrypt directo): se vuelve a guardar con el esquema vigente.
            string rehashed = _hasher.Hash(password);
            await _db.Users.Where(u => u.Id == user.Id).ExecuteUpdateAsync(x => x.SetProperty(u => u.Password, rehashed), ct);
        }

        // Recién con la contraseña validada se dice por qué no puede entrar.
        EnsureUserAndCompanyAllowed(user, tenant);

        List<BranchResponse> branches = ActiveBranches(user);
        if (branches.Count == 0)
            throw new CodedException(StatusCodes.Status403Forbidden, ErrorCodes.NoActiveBranch,
                "El usuario no tiene sucursales activas asignadas. Contacta al administrador");

        _limiter.Reset(userKey);

        // Con una sola sucursal la sesión ya queda en ella; con varias, el usuario elige después (select-branch).
        Guid? branchId = branches.Count == 1 ? branches[0].Id : null;
        RefreshToken refresh = NewRefreshToken(user.Id, Guid.CreateVersion7(), branchId, out string rawRefresh);
        _db.RefreshTokens.Add(refresh);
        _audit.Stage(AuditEvents.LoginSucceeded, "user", user.Id.ToString(), $"{user.Email} inició sesión",
            branchId: branchId, actor: new AuditActor(user.Id, user.Email));
        await _db.SaveChangesAsync(ct);

        SignedToken access = _jwt.CreateUserToken(Claims(tenant, user, branchId));
        return new AuthResponse(access.Token, rawRefresh, access.ExpiresIn, branches.Count > 1 ? branches : []);
    }

    // ---------------------------------------------------------------- refresh

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct = default)
    {
        TenantInfo tenant = await RequireHeaderTenantAsync(ct);
        RefreshToken current = await RotateAsync(request.RefreshToken, null, ct);

        User user = await UserBundle().AsNoTracking().FirstAsync(u => u.Id == current.UserId, ct);
        try
        {
            EnsureUserAndCompanyAllowed(user, tenant);
        }
        catch (ApiException)
        {
            await RevokeFamilyAsync(current.FamilyId, "user_or_company_blocked", ct);
            throw;
        }

        // La sucursal de la sesión sigue valiendo solo si el empleado sigue activo en ella.
        Guid? branchId = current.BranchId is { } b && ActiveBranches(user).Any(x => x.Id == b) ? b : null;
        RefreshToken next = NewRefreshToken(user.Id, current.FamilyId, branchId, out string rawRefresh);
        _db.RefreshTokens.Add(next);
        await _db.SaveChangesAsync(ct);

        SignedToken access = _jwt.CreateUserToken(Claims(tenant, user, branchId));
        return new AuthResponse(access.Token, rawRefresh, access.ExpiresIn, []);
    }

    /// <summary>
    /// Valida el refresh token y lo marca como usado de forma atómica (un solo uso aunque lleguen dos peticiones a la vez).
    /// Si ya estaba revocado es un reuso: se revoca toda la familia.
    /// </summary>
    private async Task<RefreshToken> RotateAsync(string? rawToken, Guid? expectedUserId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
            throw new TokenInvalidException("La sesión venció. Vuelve a iniciar sesión");

        string hash = OpaqueToken.Hash(rawToken.Trim());
        RefreshToken? token = await _db.RefreshTokens.AsNoTracking().FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (token is null || (expectedUserId is not null && token.UserId != expectedUserId))
            throw new TokenInvalidException("La sesión venció. Vuelve a iniciar sesión");

        DateTime now = DateTime.UtcNow;
        if (token.RevokedAt is not null)
        {
            await RevokeFamilyAsync(token.FamilyId, "reuse", ct);
            _logger.LogWarning("Reuso de refresh token detectado (usuario {UserId}, familia {FamilyId}): se revocó la familia",
                token.UserId, token.FamilyId);
            throw new TokenInvalidException("La sesión se cerró por seguridad. Vuelve a iniciar sesión");
        }
        if (token.ExpiresAt <= now)
            throw new TokenInvalidException("La sesión venció. Vuelve a iniciar sesión");

        // «Cerrar todas las sesiones» de la plataforma alcanza también a los refresh emitidos antes.
        if (_tenant.Current?.SessionsRevokedAt is { } revokedAt && token.CreatedAt < DateTime.SpecifyKind(revokedAt, DateTimeKind.Utc))
        {
            await RevokeFamilyAsync(token.FamilyId, "sessions_revoked", ct);
            throw new CodedException(StatusCodes.Status401Unauthorized, ErrorCodes.SessionRevoked,
                "Tu sesión fue cerrada. Vuelve a iniciar sesión");
        }

        int updated = await _db.RefreshTokens
            .Where(t => t.Id == token.Id && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now).SetProperty(t => t.RevokedReason, "rotated"), ct);
        if (updated == 0)
        {
            // Otra petición lo usó en este mismo instante: se trata igual que un reuso.
            await RevokeFamilyAsync(token.FamilyId, "reuse", ct);
            throw new TokenInvalidException("La sesión se cerró por seguridad. Vuelve a iniciar sesión");
        }
        return token;
    }

    // ---------------------------------------------------------------- logout

    public async Task LogoutAsync(LogoutRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken)) return;
        string slug = HeaderTenant();
        TenantInfo? tenant = _tenant.Current ?? (slug.Length > 0 ? await _registry.FindBySlugAsync(slug, ct) : null);
        if (tenant is null) return;
        if (!_tenant.HasTenant) _tenant.Use(tenant);

        string hash = OpaqueToken.Hash(request.RefreshToken.Trim());
        var session = await _db.RefreshTokens.Where(t => t.TokenHash == hash)
            .Select(t => new { t.FamilyId, t.UserId, t.BranchId, t.User.Email }).FirstOrDefaultAsync(ct);
        if (session is null) return;
        await RevokeFamilyAsync(session.FamilyId, "logout", ct);
        await _audit.WriteAsync(AuditEvents.Logout, "user", session.UserId.ToString(), $"{session.Email} cerró sesión",
            branchId: session.BranchId, actor: new AuditActor(session.UserId, session.Email), ct: ct);
    }

    // ---------------------------------------------------------------- select-branch

    public async Task<AuthResponse> SelectBranchAsync(SelectBranchRequest request, CancellationToken ct = default)
    {
        Guid userId = _currentUser.RequireUserId();
        TenantInfo tenant = _tenant.Current ?? throw new UnauthorizedException();
        if (_http.HttpContext?.User.HasClaim(c => c.Type == AppClaims.ImpersonatedBy) == true)
            throw new BusinessRuleException("En una sesión de soporte no se cambia de sucursal");

        User user = await UserBundle().AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new UnauthorizedException();
        EnsureUserAndCompanyAllowed(user, tenant);

        // Solo se puede operar en sucursales activas asignadas al empleado del usuario. Sin sucursal (o el UUID nulo) es la vista
        // «Todas las sucursales»: la regla es la del servicio de alcance (más de una sucursal y el permiso de la vista consolidada).
        List<BranchResponse> active = ActiveBranches(user);
        Guid? branchId = Ids.Has(request.BranchId) ? request.BranchId : null;
        if (branchId is null ? !await _branchScope.CanSeeAllAsync(ct) : active.All(b => b.Id != branchId))
            throw new ForbiddenException(branchId is null
                ? BranchScope.AllBranchesMessage
                : "No tienes acceso a la sucursal seleccionada");

        RefreshToken current = await RotateAsync(request.RefreshToken, userId, ct);
        RefreshToken next = NewRefreshToken(userId, current.FamilyId, branchId, out string rawRefresh);
        _db.RefreshTokens.Add(next);
        _audit.Stage(AuditEvents.BranchSelected, "user", userId.ToString(),
            branchId is { } id ? $"{user.Email} cambió a la sucursal #{id}" : $"{user.Email} pasó a ver todas las sucursales",
            branchId: branchId);
        await _db.SaveChangesAsync(ct);

        SignedToken access = _jwt.CreateUserToken(Claims(tenant, user, branchId));
        return new AuthResponse(access.Token, rawRefresh, access.ExpiresIn, []);
    }

    // ---------------------------------------------------------------- change-password

    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct = default)
    {
        Guid userId = _currentUser.RequireUserId();
        TenantInfo tenant = _tenant.Current ?? throw new UnauthorizedException();
        _limiter.Check($"change-password:{tenant.Slug}:{userId}", 10, LoginWindow);

        User user = await _db.Users.Include(u => u.Employee).FirstOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new UnauthorizedException();
        // 400 y no 401: un 401 haría que el frontend intente renovar la sesión y la cierre.
        if (!_hasher.Verify(request.CurrentPassword ?? "", user.Password))
            throw new ValidationFailedException("La contraseña actual no es correcta",
                [new FieldError("currentPassword", "La contraseña actual no es correcta")]);

        Guid? keepFamily = null;
        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            string hash = OpaqueToken.Hash(request.RefreshToken.Trim());
            keepFamily = await _db.RefreshTokens
                .Where(t => t.TokenHash == hash && t.UserId == userId && t.RevokedAt == null)
                .Select(t => (Guid?)t.FamilyId).FirstOrDefaultAsync(ct);
        }

        DateTime now = DateTime.UtcNow;
        await _db.InTransactionAsync(async () =>
        {
            user.Password = _hasher.Hash(request.NewPassword!);
            user.PasswordChangedAt = now;
            _audit.Stage(AuditEvents.PasswordChanged, "user", user.Id.ToString(), $"{user.Email} cambió su contraseña");
            await _db.SaveChangesAsync(ct);
            // Se cierran las demás sesiones; la actual (la de este refresh) sigue abierta.
            await _db.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAt == null && (keepFamily == null || t.FamilyId != keepFamily))
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now).SetProperty(t => t.RevokedReason, "password_changed"), ct);
            await InvalidateResetTokensAsync(userId, now, ct);
            await _email.EnqueueAsync(_db, EmailTemplates.PasswordChangedKind, user.Email, user.Employee.FullName,
                EmailTemplates.PasswordChanged(user.Employee.FullName, tenant.Name), tenant.Slug, ct);
        }, ct);
        _email.Wake();
    }

    // ---------------------------------------------------------------- forgot / reset

    public async Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken ct = default)
    {
        string email = Emails.Normalize(request.Email);
        string slug = HeaderTenant();
        _limiter.Check($"forgot-ip:{Ip}", 20, ForgotWindow);
        if (email.Length > 0) _limiter.Check($"forgot-email:{slug}:{email}", 5, ForgotWindow);

        // Siempre la misma respuesta (200 con el mismo mensaje): no se revela si la empresa o el correo existen.
        if (email.Length == 0 || slug.Length == 0) return;
        TenantInfo? tenant = await _registry.FindBySlugAsync(slug, ct);
        if (tenant is null || tenant.Status == TenantStatus.PROVISIONING) return;
        _tenant.Use(tenant);

        User? user = await _db.Users.Include(u => u.Employee).AsNoTracking().FirstOrDefaultAsync(u => u.Email == email, ct);
        if (user is null || !user.IsActive) return;

        string rawToken = OpaqueToken.New();
        string? link = _links.AppResetPassword(tenant.Slug, rawToken);
        if (link is null)
        {
            _logger.LogError("Falta App:BaseUrl: no se puede generar el enlace de recuperación de contraseña");
            return;
        }

        DateTime now = DateTime.UtcNow;
        await _db.InTransactionAsync(async () =>
        {
            // Pedir un enlace nuevo invalida los anteriores.
            await InvalidateResetTokensAsync(user.Id, now, ct);
            _db.PasswordResetTokens.Add(new PasswordResetToken
            {
                UserId = user.Id,
                TokenHash = OpaqueToken.Hash(rawToken),
                CreatedAt = now,
                ExpiresAt = now + ResetTokenLifetime,
                RequestedIp = Ip,
            });
            _audit.Stage(AuditEvents.PasswordResetRequested, "user", user.Id.ToString(),
                $"Se pidió un enlace de recuperación para {user.Email}", actor: new AuditActor(null, user.Email));
            await _db.SaveChangesAsync(ct);
            await _email.EnqueueAsync(_db, EmailTemplates.PasswordResetKind, user.Email, user.Employee.FullName,
                EmailTemplates.PasswordReset(user.Employee.FullName, tenant.Name, link, (int)ResetTokenLifetime.TotalMinutes),
                tenant.Slug, ct);
        }, ct);
        _email.Wake();
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken ct = default)
    {
        _limiter.Check($"reset-ip:{Ip}", 20, ForgotWindow);
        const string invalidLink = "El enlace de recuperación no es válido o ya venció. Pide uno nuevo";

        string slug = HeaderTenant();
        TenantInfo? tenant = slug.Length > 0 ? await _registry.FindBySlugAsync(slug, ct) : null;
        if (tenant is null || tenant.Status == TenantStatus.PROVISIONING) throw new TokenInvalidException(invalidLink);
        _tenant.Use(tenant);

        string hash = OpaqueToken.Hash(request.Token!.Trim());
        DateTime now = DateTime.UtcNow;
        PasswordResetToken? token = await _db.PasswordResetTokens.FirstOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (token is null || token.UsedAt is not null || token.InvalidatedAt is not null || token.ExpiresAt <= now)
            throw new TokenInvalidException(invalidLink);

        User user = await _db.Users.Include(u => u.Employee).FirstAsync(u => u.Id == token.UserId, ct);
        if (!user.IsActive) throw new TokenInvalidException(invalidLink);

        await _db.InTransactionAsync(async () =>
        {
            // Un solo uso, aunque lleguen dos peticiones a la vez con el mismo enlace.
            int claimed = await _db.PasswordResetTokens
                .Where(t => t.Id == token.Id && t.UsedAt == null && t.InvalidatedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, now), ct);
            if (claimed == 0) throw new TokenInvalidException(invalidLink);

            user.Password = _hasher.Hash(request.NewPassword!);
            user.PasswordChangedAt = now;
            _audit.Stage(AuditEvents.PasswordReset, "user", user.Id.ToString(), $"{user.Email} restableció su contraseña por enlace",
                actor: new AuditActor(user.Id, user.Email));
            await _db.SaveChangesAsync(ct);
            await InvalidateResetTokensAsync(user.Id, now, ct);
            // Recuperar la contraseña cierra todas las sesiones del usuario.
            await _db.RefreshTokens.Where(t => t.UserId == user.Id && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now).SetProperty(t => t.RevokedReason, "password_reset"), ct);
            await _email.EnqueueAsync(_db, EmailTemplates.PasswordChangedKind, user.Email, user.Employee.FullName,
                EmailTemplates.PasswordChanged(user.Employee.FullName, tenant.Name), tenant.Slug, ct);
        }, ct);
        _email.Wake();
        _limiter.Reset($"login-user:{tenant.Slug}:{user.Email}");
    }

    // ---------------------------------------------------------------- apoyo

    /// <summary>Usuario desactivado o empresa suspendida/vencida (ADR 0003): se informa solo tras validar la contraseña.</summary>
    private static void EnsureUserAndCompanyAllowed(User user, TenantInfo tenant)
    {
        if (!user.IsActive)
            throw new CodedException(StatusCodes.Status403Forbidden, ErrorCodes.UserDisabled,
                "El usuario está desactivado. Contacta al administrador");

        TenantStatus status = tenant.EffectiveStatus(DateTime.UtcNow);
        if (status is TenantStatus.SUSPENDED or TenantStatus.PROVISIONING)
            throw new CodedException(StatusCodes.Status403Forbidden, ErrorCodes.CompanySuspended,
                "La clínica está suspendida. Contacta al proveedor del servicio");
        // Vencida o cancelada: solo entra el administrador, para renovar (el resto de la API queda bloqueada en el middleware).
        if (TenantStatusRules.IsLocked(status) && user.Roles.All(r => !SystemRoles.IsAdmin(r.Code)))
            throw new CodedException(StatusCodes.Status403Forbidden, ErrorCodes.CompanyExpired,
                "La suscripción de la clínica venció. Pide al administrador que la renueve");
    }

    private string HeaderTenant() =>
        (_http.HttpContext?.Request.Headers[TenantResolver.Header].FirstOrDefault() ?? "").Trim().ToLowerInvariant();

    private async Task<TenantInfo> RequireHeaderTenantAsync(CancellationToken ct)
    {
        if (_tenant.Current is { } current) return current;
        string slug = HeaderTenant();
        TenantInfo? tenant = slug.Length > 0 ? await _registry.FindBySlugAsync(slug, ct) : null;
        if (tenant is null || tenant.Status == TenantStatus.PROVISIONING)
            throw new TokenInvalidException("La sesión venció. Vuelve a iniciar sesión");
        _tenant.Use(tenant);
        return tenant;
    }

    private RefreshToken NewRefreshToken(Guid userId, Guid familyId, Guid? branchId, out string raw)
    {
        raw = OpaqueToken.New();
        DateTime now = DateTime.UtcNow;
        return new RefreshToken
        {
            UserId = userId,
            TokenHash = OpaqueToken.Hash(raw),
            FamilyId = familyId,
            BranchId = branchId,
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

    private Task InvalidateResetTokensAsync(Guid userId, DateTime now, CancellationToken ct) =>
        _db.PasswordResetTokens.Where(t => t.UserId == userId && t.UsedAt == null && t.InvalidatedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.InvalidatedAt, now), ct);

    private IQueryable<User> UserBundle() => _db.Users
        .Include(u => u.Roles)
        .Include(u => u.Employee).ThenInclude(e => e.EmployeeBranches).ThenInclude(eb => eb.Branch)
        .AsSplitQuery();

    private static List<BranchResponse> ActiveBranches(User user) => user.Employee.EmployeeBranches
        .Where(eb => eb.Active)
        .OrderBy(eb => eb.BranchId)
        .Select(eb => BranchResponse.From(eb.Branch))
        .ToList();

    private static UserTokenClaims Claims(TenantInfo tenant, User user, Guid? branchId) => new(
        tenant.Slug, tenant.Schema, user.Id, user.EmployeeId, user.Email,
        user.Roles.Select(r => r.Code).ToList(), RolePermissions.Effective(user.Roles), branchId);
}

/// <summary>Cierre de sesiones de un usuario desde la gestión de usuarios (al desactivarlo o eliminarlo).</summary>
public static class UserSessions
{
    public static Task RevokeAllAsync(TenantDbContext db, Guid userId, string reason, CancellationToken ct)
    {
        DateTime now = DateTime.UtcNow;
        return db.RefreshTokens.Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now).SetProperty(t => t.RevokedReason, reason), ct);
    }
}
