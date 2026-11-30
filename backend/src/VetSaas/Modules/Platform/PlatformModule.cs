using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VetSaas.Modules.Billing.Application;
using VetSaas.Modules.Billing.Infrastructure;
using VetSaas.Modules.Platform.Application;
using VetSaas.Modules.Platform.Domain;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Security;
using VetSaas.Shared.Infrastructure.Tenancy;
using VetSaas.Shared.Infrastructure.Time;

namespace VetSaas.Modules.Platform;

public sealed record PlatformLoginRequest(string? Email, string? Password, string? Code = null);

public sealed record PlatformLoginResponse(
    string Token,
    string Name,
    string Email,
    PlatformRole Role,
    bool TotpEnabled);

public interface IPlatformService
{
    Task<PlatformLoginResponse> LoginAsync(PlatformLoginRequest request, string? ipAddress, CancellationToken ct = default);
    /// <summary>Crea el superadmin inicial y, si se configuró, la primera empresa (solo cuando aún no existen).</summary>
    Task BootstrapAsync(CancellationToken ct = default);
}

public sealed class PlatformService : IPlatformService
{
    private static readonly TimeSpan LoginWindow = TimeSpan.FromMinutes(15);

    private readonly PlatformDbContext _db;
    private readonly PlanSeeder _planSeeder;
    private readonly ITenantProvisioner _provisioner;
    private readonly IPasswordHasher _hasher;
    private readonly IJwtService _jwt;
    private readonly TotpService _totp;
    private readonly AttemptLimiter _limiter;
    private readonly IPlatformAuditService _audit;
    private readonly IClock _clock;
    private readonly IConfiguration _configuration;
    private readonly ILogger<PlatformService> _logger;

    public PlatformService(PlatformDbContext db, PlanSeeder planSeeder, ITenantProvisioner provisioner, IPasswordHasher hasher,
        IJwtService jwt, TotpService totp, AttemptLimiter limiter, IPlatformAuditService audit, IClock clock,
        IConfiguration configuration, ILogger<PlatformService> logger)
    {
        _db = db;
        _planSeeder = planSeeder;
        _provisioner = provisioner;
        _hasher = hasher;
        _jwt = jwt;
        _totp = totp;
        _limiter = limiter;
        _audit = audit;
        _clock = clock;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<PlatformLoginResponse> LoginAsync(PlatformLoginRequest request, string? ipAddress,
        CancellationToken ct = default)
    {
        string email = (request.Email ?? "").Trim().ToLowerInvariant();
        _limiter.Check($"platform-login-ip:{ipAddress ?? "unknown"}", 30, LoginWindow);
        string? emailKey = string.IsNullOrEmpty(email) ? null : $"platform-login-email:{email}";
        if (emailKey is not null)
            _limiter.Check(emailKey, 5, LoginWindow);

        PlatformAdmin? admin = await _db.Admins.FirstOrDefaultAsync(a => a.Email == email, ct);
        if (admin is null || !admin.IsActive || !_hasher.Verify(request.Password ?? "", admin.PasswordHash))
            throw new UnauthorizedException("Usuario o contraseña incorrectos");

        if (admin.TotpEnabled)
        {
            if (string.IsNullOrWhiteSpace(request.Code))
                throw new CodedException(StatusCodes.Status401Unauthorized, ErrorCodes.TwoFactorRequired,
                    "Ingresa el código de verificación en dos pasos");

            if (admin.TotpSecret is null || !TotpService.Verify(_totp.Unprotect(admin.TotpSecret), request.Code))
                throw new UnauthorizedException("Código de verificación incorrecto");
        }

        if (emailKey is not null)
            _limiter.Reset(emailKey);

        admin.LastLoginAt = PlatformTime.UtcNow();
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsAsync(admin.Id, admin.Email, "platform.login", "platform_admin", admin.Id.ToString(), null,
            $"Inicio de sesión en plataforma de {admin.Email}", new { twoFactor = admin.TotpEnabled }, ct);

        return new PlatformLoginResponse(
            _jwt.CreatePlatformToken(admin.Id, admin.Email, admin.Role),
            admin.Name,
            admin.Email,
            admin.Role,
            admin.TotpEnabled);
    }

    public async Task BootstrapAsync(CancellationToken ct = default)
    {
        await _planSeeder.SeedAsync(ct);

        string? email = _configuration["Platform:BootstrapAdminEmail"]?.Trim().ToLowerInvariant();
        string? password = _configuration["Platform:BootstrapAdminPassword"];
        if (!await _db.Admins.AnyAsync(ct))
        {
            // Seguridad: sin credenciales explícitas no se crea ningún superadmin por defecto.
            if (string.IsNullOrEmpty(email) || password is null || password.Length < 12)
                _logger.LogWarning("No existe ningún superadmin y no se definió Platform:BootstrapAdminEmail / " +
                                   "Platform:BootstrapAdminPassword (mínimo 12 caracteres). Defínalos para crear el inicial.");
            else
            {
                _db.Admins.Add(new PlatformAdmin
                {
                    Email = email,
                    Name = "Superadmin",
                    PasswordHash = _hasher.Hash(password),
                    Role = PlatformRole.OWNER,
                    CreatedAt = _clock.Now,
                });
                await _db.SaveChangesAsync(ct);
                _logger.LogInformation("Superadmin inicial '{Email}' creado.", email);
            }
        }

        // Primera empresa opcional, para que una instalación nueva quede lista sin pasar por el panel.
        string? slug = _configuration["Tenancy:BootstrapTenant:Slug"];
        if (!string.IsNullOrWhiteSpace(slug) && !await _db.Tenants.AnyAsync(ct))
        {
            IConfigurationSection section = _configuration.GetSection("Tenancy:BootstrapTenant");
            await _provisioner.CreateAsync(new NewTenant(
                slug, section["Name"] ?? slug, section["AdminUsername"] ?? "", section["AdminPassword"] ?? "",
                section["AdminEmail"], section["BranchName"], section["BranchLocation"], section["Industry"]), ct);
        }
    }
}

public static class PlatformEndpoints
{
    public const string SuperAdminPolicy = "SuperAdmin";
    public const string PlatformOwnerPolicy = "PlatformOwner";

    public static void MapPlatformEndpoints(this WebApplication app)
    {
        app.MapPost("/api/platform/auth/login", async (PlatformLoginRequest request, HttpContext context,
                IPlatformService service, CancellationToken ct) =>
            Results.Ok(await service.LoginAsync(request, context.Connection.RemoteIpAddress?.ToString(), ct)))
            .WithTags("Platform");

        // Todo el grupo /api/platform (salvo el login) exige sesión de superadmin vigente y cuenta activa.
        RouteGroupBuilder platform = app.MapGroup("/api/platform")
            .WithTags("Platform")
            .RequireAuthorization(SuperAdminPolicy)
            .AddEndpointFilter(ValidateAdminSessionAsync);

        // ---- Dashboard, auditoría y estado del sistema ----

        platform.MapGet("/dashboard", async (IPlatformTenantService service, CancellationToken ct) =>
            Results.Ok(await service.GetDashboardAsync(ct)));

        platform.MapGet("/audit-log", async (IPlatformAuditService service, CancellationToken ct,
                Guid? tenantId = null, string? action = null, string? actor = null,
                DateTime? from = null, DateTime? to = null, int page = 1, int pageSize = 25) =>
            Results.Ok(await service.QueryAsync(tenantId, action, actor, from, to, page, pageSize, ct)));

        platform.MapGet("/system", async (IPlatformSystemService service, CancellationToken ct) =>
            Results.Ok(await service.GetStatusAsync(ct)));

        // ---- Mi cuenta y 2FA ----

        platform.MapGet("/me", async (IPlatformActor actor, IPlatformTeamService service, CancellationToken ct) =>
            Results.Ok(await service.GetMeAsync(actor.AdminId, ct)));

        platform.MapPost("/me/2fa/setup", async (IPlatformActor actor, IPlatformTeamService service, CancellationToken ct) =>
            Results.Ok(await service.BeginTwoFactorAsync(actor.AdminId, ct)));

        platform.MapPost("/me/2fa/enable", async (TwoFactorCodeRequest request, IPlatformActor actor,
                IPlatformTeamService service, CancellationToken ct) =>
        {
            await service.EnableTwoFactorAsync(actor.AdminId, request.Code, ct);
            return Results.Ok(new MessageResponse("2FA activado"));
        });

        platform.MapPost("/me/2fa/disable", async (TwoFactorCodeRequest request, IPlatformActor actor,
                IPlatformTeamService service, CancellationToken ct) =>
        {
            await service.DisableTwoFactorAsync(actor.AdminId, request.Code, ct);
            return Results.Ok(new MessageResponse("2FA desactivado"));
        });

        // ---- Equipo de plataforma (solo OWNER) ----

        RouteGroupBuilder team = platform.MapGroup("/team").RequireAuthorization(PlatformOwnerPolicy);

        team.MapGet("/", async (IPlatformTeamService service, CancellationToken ct) =>
            Results.Ok(await service.ListAsync(ct)));

        team.MapPost("/", async (CreateTeamMemberRequest request, IPlatformTeamService service, CancellationToken ct) =>
        {
            TeamMemberResponse created = await service.CreateAsync(request, ct);
            return Results.Created($"/api/platform/team/{created.Id}", created);
        });

        team.MapPut("/{id:guid}", async (Guid id, UpdateTeamMemberRequest request, IPlatformActor actor,
                IPlatformTeamService service, CancellationToken ct) =>
            Results.Ok(await service.UpdateAsync(actor.AdminId, id, request, ct)));

        team.MapPost("/{id:guid}/reset-password", async (Guid id, ResetTeamPasswordRequest request,
                IPlatformTeamService service, CancellationToken ct) =>
        {
            await service.ResetPasswordAsync(id, request.NewPassword, ct);
            return Results.Ok(new MessageResponse("Contraseña restablecida y sesiones cerradas"));
        });

        team.MapDelete("/{id:guid}/2fa", async (Guid id, IPlatformTeamService service, CancellationToken ct) =>
        {
            await service.ResetTwoFactorAsync(id, ct);
            return Results.Ok(new MessageResponse("2FA desactivado"));
        });

        // ---- Empresas ----

        RouteGroupBuilder tenants = platform.MapGroup("/tenants");

        tenants.MapGet("/", async (IPlatformTenantService service, CancellationToken ct,
                string? search = null, string? status = null, string? sort = null, int page = 1, int pageSize = 20) =>
            Results.Ok(await service.ListAsync(search, status, sort, page, pageSize, ct)));

        tenants.MapGet("/{id:guid}", async (Guid id, IPlatformTenantService service, CancellationToken ct) =>
            Results.Ok(await service.GetAsync(id, ct)));

        tenants.MapPost("/", async (CreateTenantRequest request, IPlatformTenantService service, CancellationToken ct) =>
        {
            TenantDetailResponse created = await service.CreateAsync(request, ct);
            return Results.Created($"/api/platform/tenants/{created.Id}", created);
        });

        tenants.MapPut("/{id:guid}", async (Guid id, UpdateTenantRequest request, IPlatformTenantService service,
                CancellationToken ct) =>
            Results.Ok(await service.UpdateAsync(id, request, ct)));

        tenants.MapPost("/{id:guid}/suspend", async (Guid id, SuspendTenantRequest request, IPlatformTenantService service,
                CancellationToken ct) =>
            Results.Ok(await service.SuspendAsync(id, request.Reason, ct)))
            .RequireAuthorization(PlatformOwnerPolicy);

        tenants.MapPost("/{id:guid}/reactivate", async (Guid id, IPlatformTenantService service, CancellationToken ct) =>
            Results.Ok(await service.ReactivateAsync(id, ct)))
            .RequireAuthorization(PlatformOwnerPolicy);

        tenants.MapPost("/{id:guid}/extend-trial", async (Guid id, ExtendTrialRequest request, IPlatformTenantService service,
                CancellationToken ct) =>
            Results.Ok(await service.ExtendTrialAsync(id, request.Days, ct)));

        tenants.MapPost("/{id:guid}/revoke-sessions", async (Guid id, IPlatformTenantService service, CancellationToken ct) =>
        {
            await service.RevokeSessionsAsync(id, ct);
            return Results.Ok(new MessageResponse("Sesiones de la empresa cerradas"));
        });

        tenants.MapPut("/{id:guid}/users/{userId:long}/enabled", async (Guid id, long userId,
                SetTenantUserEnabledRequest request, IPlatformTenantService service, CancellationToken ct) =>
        {
            await service.SetUserEnabledAsync(id, userId, request.IsEnabled, ct);
            return Results.Ok(new MessageResponse(request.IsEnabled ? "Usuario habilitado" : "Usuario deshabilitado"));
        });

        tenants.MapPost("/{id:guid}/impersonate", async (Guid id, ImpersonateTenantRequest request,
                IPlatformTenantService service, CancellationToken ct) =>
            Results.Ok(await service.ImpersonateAsync(id, request.Reason, ct)));

        tenants.MapGet("/{id:guid}/subscriptions", async (Guid id, IAdminSubscriptionService service, CancellationToken ct) =>
            Results.Ok(await service.HistoryAsync(id, ct)));

        tenants.MapGet("/{id:guid}/entitlements", async (Guid id, IPlanLimitService limits, CancellationToken ct) =>
            Results.Ok(await limits.GetTenantSubscriptionAsync(id, ct)));

        tenants.MapPut("/{id:guid}/addons", async (Guid id, SetTenantAddonsRequest request,
                IAdminSubscriptionService service, CancellationToken ct) =>
            Results.Ok(await service.SetAddonsAsync(id, request, ct)))
            .RequireAuthorization(PlatformOwnerPolicy);

        tenants.MapPost("/{id:guid}/activate", async (Guid id, ManualActivationRequest request,
                ISubscriptionBillingService billing, CancellationToken ct) =>
            Results.Ok(await billing.ActivateManualAsync(id, request, ct)))
            .RequireAuthorization(PlatformOwnerPolicy);

        // ---- Catálogo de planes y módulos (escribir: solo OWNER) ----

        RouteGroupBuilder plans = platform.MapGroup("/plans");

        plans.MapGet("/", async (IPlanService service, CancellationToken ct) =>
            Results.Ok(await service.ListAllAsync(ct)));

        plans.MapPost("/", async (SavePlanDto request, IPlanService service, CancellationToken ct) =>
        {
            AdminPlanDto created = await service.CreateAsync(request, ct);
            return Results.Created($"/api/platform/plans/{created.Id}", created);
        }).RequireAuthorization(PlatformOwnerPolicy);

        plans.MapPut("/{id:guid}", async (Guid id, SavePlanDto request, IPlanService service, CancellationToken ct) =>
            Results.Ok(await service.UpdateAsync(id, request, ct)))
            .RequireAuthorization(PlatformOwnerPolicy);

        RouteGroupBuilder addons = platform.MapGroup("/addons");

        addons.MapGet("/", async (IAddonService service, CancellationToken ct) =>
            Results.Ok(await service.ListAllAsync(ct)));

        addons.MapPost("/", async (SaveAddonDto request, IAddonService service, CancellationToken ct) =>
        {
            AdminAddonDto created = await service.CreateAsync(request, ct);
            return Results.Created($"/api/platform/addons/{created.Id}", created);
        }).RequireAuthorization(PlatformOwnerPolicy);

        addons.MapPut("/{id:guid}", async (Guid id, SaveAddonDto request, IAddonService service, CancellationToken ct) =>
            Results.Ok(await service.UpdateAsync(id, request, ct)))
            .RequireAuthorization(PlatformOwnerPolicy);

        // ---- Pagos y job de facturación ----

        RouteGroupBuilder payments = platform.MapGroup("/payments");

        payments.MapGet("/", async (ISubscriptionBillingService billing, CancellationToken ct,
                string? search = null, string? status = null, Guid? tenantId = null, int page = 1, int pageSize = 25) =>
            Results.Ok(await billing.ListAllPaymentsAsync(search, status, tenantId, page, pageSize, ct)));

        payments.MapPost("/{id:guid}/refund", async (Guid id, ISubscriptionBillingService billing, CancellationToken ct) =>
            Results.Ok(await billing.RefundAsync(id, ct)))
            .RequireAuthorization(PlatformOwnerPolicy);

        platform.MapPost("/billing/run-job", async (IBillingJobService job, IPlatformAuditService audit, CancellationToken ct) =>
        {
            BillingJobResultDto result = await job.RunAsync(ct);
            await audit.LogAsync("billing.run_job", "billing", null, null,
                $"Job de facturación ejecutado manualmente ({result.TrialsExpired} pruebas vencidas, {result.SubscriptionsCancelled} canceladas, {result.SubscriptionsLapsed} impagos, {result.AddonsApplied} bajas aplicadas)",
                result, ct);
            return Results.Ok(result);
        }).RequireAuthorization(PlatformOwnerPolicy);
    }

    /// <summary>
    /// Verifica en cada petición al panel que el superadmin siga activo y que el token no haya sido emitido
    /// antes de un cierre forzado de sesiones (deshabilitación o cambio de contraseña).
    /// </summary>
    private static async ValueTask<object?> ValidateAdminSessionAsync(EndpointFilterInvocationContext invocation,
        EndpointFilterDelegate next)
    {
        HttpContext http = invocation.HttpContext;
        ClaimsPrincipal user = http.User;
        if (!Guid.TryParse(user.FindFirst(AppClaims.AdminId)?.Value, out Guid adminId))
            throw new UnauthorizedException("No se pudo autenticar la solicitud");

        PlatformDbContext db = http.RequestServices.GetRequiredService<PlatformDbContext>();
        PlatformAdmin? admin = await db.Admins.AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == adminId, http.RequestAborted);

        if (admin is null || !admin.IsActive)
            throw new CodedException(StatusCodes.Status401Unauthorized, ErrorCodes.SessionRevoked,
                "Tu sesión fue cerrada o tu cuenta está desactivada");

        if (admin.SessionsRevokedAt is { } revokedAt
            && long.TryParse(user.FindFirst("nbf")?.Value, out long nbf)
            && DateTimeOffset.FromUnixTimeSeconds(nbf).UtcDateTime < revokedAt)
            throw new CodedException(StatusCodes.Status401Unauthorized, ErrorCodes.SessionRevoked,
                "Tu sesión fue cerrada. Vuelve a iniciar sesión");

        return await next(invocation);
    }
}
