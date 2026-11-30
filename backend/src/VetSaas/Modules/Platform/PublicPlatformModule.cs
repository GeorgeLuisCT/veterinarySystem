using System.Net.Mail;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using VetSaas.Modules.Billing.Application;
using VetSaas.Modules.Platform.Application;
using VetSaas.Modules.Platform.Domain;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Security;
using VetSaas.Shared.Infrastructure.Tenancy;

namespace VetSaas.Modules.Platform;

// ---- DTOs públicos de la plataforma (web comercial vet.gaedet.com, sin X-Tenant) ----

public sealed record PublicSignupRequest(
    string? ClinicName,
    string? Slug,
    string? AdminName,
    string? AdminEmail,
    string? AdminUsername,
    string? AdminPassword,
    string? Phone = null,
    string? Ruc = null,
    string? BranchName = null,
    string? BranchLocation = null,
    bool AcceptTerms = false);

public sealed record PublicSignupResponse(
    string Slug,
    string LoginUrl,
    DateTime? TrialEndsAt);

public sealed record SlugAvailabilityResponse(
    bool Available,
    string? Reason = null);

public interface IPublicPlatformService
{
    Task<SlugAvailabilityResponse> CheckSlugAvailabilityAsync(string? slug, string? ipAddress, CancellationToken ct = default);
    Task<PublicSignupResponse> SignupAsync(PublicSignupRequest request, string? ipAddress, CancellationToken ct = default);
}

public sealed partial class PublicPlatformService : IPublicPlatformService
{
    private const int MaxSignupsPerIpPerHour = 5;
    private static readonly TimeSpan SignupWindow = TimeSpan.FromHours(1);

    private const int MaxSlugChecksPerIpPerWindow = 30;
    private static readonly TimeSpan SlugCheckWindow = TimeSpan.FromMinutes(10);

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"^[a-zA-Z0-9._-]{3,60}$")]
    private static partial Regex UsernameRegex();

    private readonly PlatformDbContext _db;
    private readonly ITenantProvisioner _provisioner;
    private readonly IPlatformAuditService _audit;
    private readonly AttemptLimiter _limiter;

    public PublicPlatformService(
        PlatformDbContext db,
        ITenantProvisioner provisioner,
        IPlatformAuditService audit,
        AttemptLimiter limiter)
    {
        _db = db;
        _provisioner = provisioner;
        _audit = audit;
        _limiter = limiter;
    }

    public async Task<SlugAvailabilityResponse> CheckSlugAvailabilityAsync(
        string? slug,
        string? ipAddress,
        CancellationToken ct = default)
    {
        _limiter.Check(
            $"public-slug-check-ip:{ipAddress ?? "unknown"}",
            MaxSlugChecksPerIpPerWindow,
            SlugCheckWindow,
            "Demasiadas consultas de disponibilidad. Espera unos minutos e inténtalo de nuevo.");

        string normalized = (slug ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(normalized))
            return new SlugAvailabilityResponse(false, "Ingresa un identificador para tu clínica.");

        if (!TenantSchema.IsValidSlug(normalized))
            return new SlugAvailabilityResponse(
                false,
                "Debe tener entre 3 y 40 caracteres: letras minúsculas, números y guiones, empezando por una letra.");

        if (TenantSchema.IsReservedSlug(normalized))
            return new SlugAvailabilityResponse(false, $"«{normalized}» es un nombre reservado del sistema.");

        string schema = TenantSchema.FromSlug(normalized);
        bool exists = await _db.Tenants.AsNoTracking()
            .AnyAsync(t => t.Slug == normalized || t.SchemaName == schema, ct);

        if (exists)
            return new SlugAvailabilityResponse(false, "Este identificador ya está en uso.");

        return new SlugAvailabilityResponse(true, null);
    }

    public async Task<PublicSignupResponse> SignupAsync(
        PublicSignupRequest request,
        string? ipAddress,
        CancellationToken ct = default)
    {
        _limiter.Check(
            $"public-signup-ip:{ipAddress ?? "unknown"}",
            MaxSignupsPerIpPerHour,
            SignupWindow,
            "Has superado el límite de registros por hora desde esta dirección. Inténtalo más tarde.");

        if (!request.AcceptTerms)
            throw new BadRequestException("Debes aceptar los términos de servicio y la política de privacidad.");

        string clinicName = (request.ClinicName ?? "").Trim();
        if (string.IsNullOrEmpty(clinicName))
            throw new BadRequestException("El nombre de la clínica es obligatorio.");
        if (clinicName.Length > 120)
            throw new BadRequestException("El nombre de la clínica no puede superar 120 caracteres.");

        string slug = (request.Slug ?? "").Trim().ToLowerInvariant();
        if (!TenantSchema.IsValidSlug(slug))
            throw new BadRequestException(
                "El identificador debe tener entre 3 y 40 caracteres: letras minúsculas, números y guiones, empezando por una letra.");
        if (TenantSchema.IsReservedSlug(slug))
            throw new BadRequestException($"«{slug}» es un nombre reservado del sistema; elige otro identificador.");

        string adminName = (request.AdminName ?? "").Trim();
        if (string.IsNullOrEmpty(adminName))
            throw new BadRequestException("El nombre del administrador es obligatorio.");
        if (adminName.Length > 120)
            throw new BadRequestException("El nombre del administrador no puede superar 120 caracteres.");

        string adminEmail = (request.AdminEmail ?? "").Trim().ToLowerInvariant();
        if (!IsValidEmail(adminEmail))
            throw new BadRequestException("Ingresa un correo electrónico válido.");

        string adminUsername = (request.AdminUsername ?? "").Trim();
        if (!UsernameRegex().IsMatch(adminUsername))
            throw new BadRequestException(
                "El usuario administrador debe tener entre 3 y 60 caracteres (letras, números, punto, guion o guion bajo).");

        string password = request.AdminPassword ?? "";
        if (password.Length < 10 || !password.Any(char.IsUpper) || !password.Any(char.IsDigit))
            throw new BadRequestException(
                "La contraseña debe tener al menos 10 caracteres, incluir una mayúscula y un número.");

        string? phone = NullIfEmpty(request.Phone);
        if (phone is not null && phone.Length > 30)
            throw new BadRequestException("El teléfono no puede superar 30 caracteres.");

        string? ruc = NullIfEmpty(request.Ruc);
        if (ruc is not null && (ruc.Length != 11 || !ruc.All(char.IsDigit)))
            throw new BadRequestException("El RUC debe tener exactamente 11 dígitos numéricos.");

        string? branchName = NullIfEmpty(request.BranchName);
        if (branchName is not null && branchName.Length > 120)
            throw new BadRequestException("El nombre de la sucursal no puede superar 120 caracteres.");

        string? branchLocation = NullIfEmpty(request.BranchLocation);
        if (branchLocation is not null && branchLocation.Length > 250)
            throw new BadRequestException("La dirección de la sucursal no puede superar 250 caracteres.");

        string schema = TenantSchema.FromSlug(slug);
        if (await _db.Tenants.AsNoTracking().AnyAsync(t => t.Slug == slug || t.SchemaName == schema, ct))
            throw new BusinessRuleException("Ya existe una clínica registrada con ese identificador.");

        Tenant tenant = await _provisioner.CreateAsync(new NewTenant(
            Slug: slug,
            Name: clinicName,
            AdminUsername: adminUsername,
            AdminPassword: password,
            AdminEmail: adminEmail,
            BranchName: branchName,
            BranchLocation: branchLocation,
            Industry: "Veterinaria",
            StartActive: false,
            ContactPhone: phone,
            Ruc: ruc,
            AdminName: adminName), ct);

        await _audit.LogAsAsync(
            actorId: null,
            actorEmail: "registro público",
            action: "tenant.signup",
            targetType: "tenant",
            targetId: tenant.Id.ToString(),
            tenantId: tenant.Id,
            summary: $"Registro público de clínica «{tenant.Name}» ({tenant.Slug})",
            metadata: new
            {
                tenant.Slug,
                adminName,
                adminEmail,
                adminUsername,
                tenant.TrialEndsAt,
            },
            ct: ct);

        return new PublicSignupResponse(
            Slug: tenant.Slug,
            LoginUrl: $"/{tenant.Slug}/login",
            TrialEndsAt: tenant.TrialEndsAt);
    }

    private static bool IsValidEmail(string email) =>
        email.Length is >= 5 and <= 160
        && EmailRegex().IsMatch(email)
        && MailAddress.TryCreate(email, out MailAddress? parsed)
        && string.Equals(parsed.Address, email, StringComparison.OrdinalIgnoreCase);

    private static string? NullIfEmpty(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>
/// Endpoints públicos de la plataforma (sin X-Tenant): catálogo de planes/módulos, cotización y registro de nuevas clínicas.
/// Se registran fuera del grupo de <see cref="VetSaas.Modules.PublicPortal.PublicPortalEndpoints"/> para no exigir empresa.
/// </summary>
public static class PublicPlatformEndpoints
{
    public static void MapPublicPlatformEndpoints(this WebApplication app)
    {
        RouteGroupBuilder plans = app.MapGroup("/api/public/plans").WithTags("PublicPlatform");

        plans.MapGet("", async (IPlanService planService, IAddonService addonService, CancellationToken ct) =>
        {
            List<PlanDto> activePlans = await planService.ListPublicAsync(ct);
            List<AddonDto> activeAddons = await addonService.ListPublicAsync(ct);
            return Results.Ok(new PlansCatalogResponse(activePlans.FirstOrDefault(), activePlans, activeAddons));
        });

        plans.MapPost("/quote", async (QuoteRequestDto request, IAddonService addonService, CancellationToken ct) =>
            Results.Ok(await addonService.QuoteAsync(request, ct)));

        RouteGroupBuilder signup = app.MapGroup("/api/public/signup").WithTags("PublicPlatform");

        signup.MapGet("/slug-available", async (string? slug, HttpContext http, IPublicPlatformService service, CancellationToken ct) =>
            Results.Ok(await service.CheckSlugAvailabilityAsync(slug, http.Connection.RemoteIpAddress?.ToString(), ct)));

        signup.MapPost("", async (PublicSignupRequest request, HttpContext http, IPublicPlatformService service, CancellationToken ct) =>
        {
            PublicSignupResponse response = await service.SignupAsync(request, http.Connection.RemoteIpAddress?.ToString(), ct);
            return Results.Created($"/api/public/signup/{response.Slug}", response);
        });
    }
}
