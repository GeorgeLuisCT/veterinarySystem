using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VetSaas.Modules.Billing.Application;
using VetSaas.Modules.Billing.Domain;
using VetSaas.Modules.Platform.Domain;
using VetSaas.Modules.Users.Domain;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Security;
using VetSaas.Shared.Infrastructure.Tenancy;
using VetSaas.Shared.Infrastructure.Time;

namespace VetSaas.Modules.Platform.Application;

public sealed record TenantListItemResponse(
    Guid Id,
    string Slug,
    string Name,
    string Schema,
    TenantStatus Status,
    TenantStatus StoredStatus,
    DateTime? TrialEndsAt,
    string? Ruc,
    string? ContactEmail,
    string? ContactPhone,
    int UsersCount,
    int BranchesCount,
    int CustomersCount,
    int PatientsCount,
    DateTime CreatedAt);

public sealed record TenantUserItemResponse(
    Guid Id,
    string LoginEmail,
    string EmployeeName,
    string Email,
    List<string> Roles,
    bool IsActive);

public sealed record TenantBranchItemResponse(
    Guid Id,
    string Name,
    string Location);

public sealed record TenantDetailResponse(
    Guid Id,
    string Slug,
    string Name,
    string Schema,
    TenantStatus Status,
    TenantStatus StoredStatus,
    DateTime? TrialEndsAt,
    string? Ruc,
    string? ContactEmail,
    string? ContactPhone,
    string? InternalNotes,
    string? SuspensionReason,
    DateTime? SuspendedAt,
    DateTime? SessionsRevokedAt,
    DateTime CreatedAt,
    int UsersCount,
    int BranchesCount,
    int CustomersCount,
    int PatientsCount,
    List<TenantUserItemResponse> Users,
    List<TenantBranchItemResponse> Branches);

public sealed record CreateTenantRequest(
    string? Slug,
    string? Name,
    string? AdminEmail,
    string? AdminPassword,
    string? BranchName,
    string? BranchLocation,
    string? Industry,
    bool StartActive = false,
    string? ContactPhone = null,
    string? Ruc = null);

public sealed record UpdateTenantRequest(
    string? Name,
    string? Ruc,
    string? ContactEmail,
    string? ContactPhone,
    string? InternalNotes);

public sealed record SuspendTenantRequest(string? Reason);
public sealed record ExtendTrialRequest(int Days);
public sealed record SetTenantUserEnabledRequest(bool IsEnabled);
public sealed record ImpersonateTenantRequest(string? Reason);
public sealed record ImpersonateTenantResponse(string Token, string Slug, string Url);

public sealed record ExpiringTrialResponse(
    Guid Id,
    string Slug,
    string Name,
    string? ContactEmail,
    DateTime TrialEndsAt,
    int DaysLeft);

public sealed record SignupPointResponse(DateOnly Date, int Count);

public sealed record PlatformDashboardResponse(
    int TotalTenants,
    Dictionary<string, int> ByStatus,
    int NewThisMonth,
    List<ExpiringTrialResponse> ExpiringTrials,
    List<SignupPointResponse> SignupsLast30Days,
    List<TenantListItemResponse> RecentSignups,
    decimal Mrr,
    string MrrCurrency,
    Dictionary<string, int> ByPlan);

public interface IPlatformTenantService
{
    Task<PagedResponse<TenantListItemResponse>> ListAsync(string? search, string? status, string? sort,
        int page, int pageSize, CancellationToken ct = default);
    Task<TenantDetailResponse> GetAsync(Guid id, CancellationToken ct = default);
    Task<TenantDetailResponse> CreateAsync(CreateTenantRequest request, CancellationToken ct = default);
    Task<TenantDetailResponse> UpdateAsync(Guid id, UpdateTenantRequest request, CancellationToken ct = default);
    Task<TenantDetailResponse> SuspendAsync(Guid id, string? reason, CancellationToken ct = default);
    Task<TenantDetailResponse> ReactivateAsync(Guid id, CancellationToken ct = default);
    Task<TenantDetailResponse> ExtendTrialAsync(Guid id, int days, CancellationToken ct = default);
    Task RevokeSessionsAsync(Guid id, CancellationToken ct = default);
    Task SetUserEnabledAsync(Guid tenantId, Guid userId, bool isEnabled, CancellationToken ct = default);
    Task<ImpersonateTenantResponse> ImpersonateAsync(Guid tenantId, string? reason, CancellationToken ct = default);
    Task<PlatformDashboardResponse> GetDashboardAsync(CancellationToken ct = default);
}

public sealed class PlatformTenantService : IPlatformTenantService
{
    private sealed record TenantCounts(int Users, int Branches, int Customers, int Patients);

    private readonly PlatformDbContext _db;
    private readonly IServiceScopeFactory _scopes;
    private readonly ITenantProvisioner _provisioner;
    private readonly ITenantRegistry _registry;
    private readonly IEntitlementService _entitlements;
    private readonly IPlatformAuditService _audit;
    private readonly IPlatformActor _actor;
    private readonly IJwtService _jwt;
    private readonly IClock _clock;
    private readonly ILogger<PlatformTenantService> _logger;

    public PlatformTenantService(PlatformDbContext db, IServiceScopeFactory scopes, ITenantProvisioner provisioner,
        ITenantRegistry registry, IEntitlementService entitlements, IPlatformAuditService audit, IPlatformActor actor,
        IJwtService jwt, IClock clock, ILogger<PlatformTenantService> logger)
    {
        _db = db;
        _scopes = scopes;
        _provisioner = provisioner;
        _registry = registry;
        _entitlements = entitlements;
        _audit = audit;
        _actor = actor;
        _jwt = jwt;
        _clock = clock;
        _logger = logger;
    }

    public async Task<PagedResponse<TenantListItemResponse>> ListAsync(string? search, string? status, string? sort,
        int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        DateTime nowUtc = PlatformTime.UtcNow();

        IQueryable<Tenant> query = _db.Tenants.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            string like = $"%{search.Trim()}%";
            query = query.Where(t =>
                EF.Functions.ILike(t.Name, like) ||
                EF.Functions.ILike(t.Slug, like) ||
                (t.ContactEmail != null && EF.Functions.ILike(t.ContactEmail, like)) ||
                (t.Ruc != null && EF.Functions.ILike(t.Ruc, like)));
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse(status.Trim(), true, out TenantStatus parsed))
        {
            query = parsed switch
            {
                TenantStatus.TRIAL => query.Where(t =>
                    t.Status == TenantStatus.TRIAL && (t.TrialEndsAt == null || t.TrialEndsAt > nowUtc)),
                TenantStatus.EXPIRED => query.Where(t =>
                    t.Status == TenantStatus.EXPIRED ||
                    (t.Status == TenantStatus.TRIAL && t.TrialEndsAt != null && t.TrialEndsAt <= nowUtc)),
                _ => query.Where(t => t.Status == parsed),
            };
        }

        query = sort?.Trim().ToLowerInvariant() switch
        {
            "name" => query.OrderBy(t => t.Name),
            "trial" => query.OrderBy(t => t.TrialEndsAt),
            "oldest" => query.OrderBy(t => t.CreatedAt),
            _ => query.OrderByDescending(t => t.CreatedAt),
        };

        int total = await query.CountAsync(ct);
        List<Tenant> rows = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        List<TenantListItemResponse> items = await MapListItemsAsync(rows, nowUtc, ct);

        return new PagedResponse<TenantListItemResponse>(items, total, page, pageSize);
    }

    public async Task<TenantDetailResponse> GetAsync(Guid id, CancellationToken ct = default)
    {
        Tenant tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct)
            ?? throw new NotFoundException("Empresa no encontrada");

        List<TenantUserItemResponse> users = [];
        List<TenantBranchItemResponse> branches = [];
        int customersCount = 0;
        int patientsCount = 0;

        if (tenant.Status != TenantStatus.PROVISIONING)
        {
            await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<ITenantContext>().Use(tenant.ToInfo());
            var tenantDb = scope.ServiceProvider.GetRequiredService<TenantDbContext>();

            List<User> userRows = await tenantDb.Users.AsNoTracking()
                .Include(u => u.Roles)
                .Include(u => u.Employee)
                .AsSplitQuery()
                .OrderBy(u => u.Id)
                .ToListAsync(ct);

            users = userRows.Select(u => new TenantUserItemResponse(
                u.Id,
                u.Email,
                u.Employee.FullName,
                u.Employee.Email,
                u.Roles.Select(r => r.Code).OrderBy(r => r).ToList(),
                u.IsActive)).ToList();

            branches = await tenantDb.Branches.AsNoTracking()
                .OrderBy(b => b.Name)
                .Select(b => new TenantBranchItemResponse(b.Id, b.Name, b.Location))
                .ToListAsync(ct);

            customersCount = await tenantDb.Customers.CountAsync(ct);
            patientsCount = await tenantDb.Animals.CountAsync(ct);
        }

        DateTime nowUtc = PlatformTime.UtcNow();
        return new TenantDetailResponse(
            tenant.Id,
            tenant.Slug,
            tenant.Name,
            tenant.SchemaName,
            tenant.EffectiveStatus(nowUtc),
            tenant.Status,
            tenant.TrialEndsAt,
            tenant.Ruc,
            tenant.ContactEmail,
            tenant.ContactPhone,
            tenant.InternalNotes,
            tenant.SuspensionReason,
            tenant.SuspendedAt,
            tenant.SessionsRevokedAt,
            tenant.CreatedAt,
            users.Count,
            branches.Count,
            customersCount,
            patientsCount,
            users,
            branches);
    }

    public async Task<TenantDetailResponse> CreateAsync(CreateTenantRequest request, CancellationToken ct = default)
    {
        Tenant tenant = await _provisioner.CreateAsync(new NewTenant(
            request.Slug ?? "",
            request.Name ?? "",
            request.AdminEmail ?? "",
            request.AdminPassword ?? "",
            request.BranchName,
            request.BranchLocation,
            request.Industry,
            request.StartActive,
            request.ContactPhone,
            request.Ruc), ct);

        await _audit.LogAsync("tenant.create", "tenant", tenant.Id.ToString(), tenant.Id,
            $"Empresa «{tenant.Name}» ({tenant.Slug}) creada ({tenant.Status})",
            new { tenant.Slug, status = tenant.Status.ToString(), tenant.TrialEndsAt }, ct);

        return await GetAsync(tenant.Id, ct);
    }

    public async Task<TenantDetailResponse> UpdateAsync(Guid id, UpdateTenantRequest request, CancellationToken ct = default)
    {
        Tenant tenant = await RequireAsync(id, ct);

        if (request.Name is not null)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
                throw new BadRequestException("El nombre de la empresa no puede estar vacío");
            tenant.Name = request.Name.Trim();
        }
        if (request.Ruc is not null)
        {
            string? ruc = NullIfEmpty(request.Ruc);
            if (ruc is not null && ruc.Length > 11)
                throw new BadRequestException("El RUC no puede superar los 11 caracteres");
            tenant.Ruc = ruc;
        }
        if (request.ContactEmail is not null)
            tenant.ContactEmail = NullIfEmpty(request.ContactEmail)?.ToLowerInvariant();
        if (request.ContactPhone is not null)
        {
            string? phone = NullIfEmpty(request.ContactPhone);
            if (phone is not null && phone.Length > 30)
                throw new BadRequestException("El teléfono de contacto es demasiado largo");
            tenant.ContactPhone = phone;
        }
        if (request.InternalNotes is not null)
        {
            string? notes = NullIfEmpty(request.InternalNotes);
            if (notes is not null && notes.Length > 2000)
                throw new BadRequestException("Las notas internas no pueden superar los 2000 caracteres");
            tenant.InternalNotes = notes;
        }

        await _db.SaveChangesAsync(ct);
        _registry.Invalidate(tenant.Slug);

        await _audit.LogAsync("tenant.update", "tenant", id.ToString(), id,
            $"Datos de «{tenant.Name}» actualizados", null, ct);

        return await GetAsync(id, ct);
    }

    public async Task<TenantDetailResponse> SuspendAsync(Guid id, string? reason, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new BadRequestException("Indica el motivo de la suspensión");

        Tenant tenant = await RequireAsync(id, ct);
        if (tenant.Status == TenantStatus.PROVISIONING)
            throw new BusinessRuleException("La empresa todavía se está creando");
        if (tenant.Status == TenantStatus.SUSPENDED)
            throw new BusinessRuleException("La empresa ya está suspendida");

        string previousStatus = tenant.Status.ToString();
        tenant.Status = TenantStatus.SUSPENDED;
        tenant.SuspensionReason = reason.Trim();
        tenant.SuspendedAt = PlatformTime.UtcNow();
        tenant.SessionsRevokedAt = PlatformTime.UtcNowSeconds();
        await _db.SaveChangesAsync(ct);
        _registry.Invalidate(tenant.Slug);
        _entitlements.Invalidate(tenant.Id);

        await _audit.LogAsync("tenant.suspend", "tenant", id.ToString(), id,
            $"«{tenant.Name}» suspendida: {tenant.SuspensionReason}",
            new { previousStatus, reason = tenant.SuspensionReason }, ct);

        return await GetAsync(id, ct);
    }

    public async Task<TenantDetailResponse> ReactivateAsync(Guid id, CancellationToken ct = default)
    {
        Tenant tenant = await RequireAsync(id, ct);
        if (tenant.Status != TenantStatus.SUSPENDED)
            throw new BusinessRuleException("Solo se pueden reactivar empresas suspendidas");

        // Prioridad: suscripción vigente → ACTIVE; prueba vigente → TRIAL; si estaba activa heredada sin suscripción → ACTIVE; si no → EXPIRED.
        string? previousStatus = await GetLastSuspendedPreviousStatusAsync(id, ct);
        DateTime nowUtc = PlatformTime.UtcNow();
        bool hasActiveSubscription = await _db.Subscriptions.AsNoTracking()
            .AnyAsync(s => s.TenantId == id && s.Status == SubscriptionStatus.ACTIVE && s.CurrentPeriodEnd > nowUtc, ct);

        if (hasActiveSubscription)
            tenant.Status = TenantStatus.ACTIVE;
        else if (tenant.TrialEndsAt is { } trialEnd)
            tenant.Status = trialEnd > nowUtc ? TenantStatus.TRIAL : TenantStatus.EXPIRED;
        else if (string.Equals(previousStatus, nameof(TenantStatus.ACTIVE), StringComparison.OrdinalIgnoreCase))
            tenant.Status = TenantStatus.ACTIVE;
        else if (string.Equals(previousStatus, nameof(TenantStatus.EXPIRED), StringComparison.OrdinalIgnoreCase)
                 || string.Equals(previousStatus, nameof(TenantStatus.CANCELLED), StringComparison.OrdinalIgnoreCase))
            tenant.Status = TenantStatus.EXPIRED;
        else
            tenant.Status = TenantStatus.ACTIVE;

        tenant.SuspensionReason = null;
        tenant.SuspendedAt = null;
        await _db.SaveChangesAsync(ct);
        _registry.Invalidate(tenant.Slug);
        _entitlements.Invalidate(tenant.Id);

        await _audit.LogAsync("tenant.reactivate", "tenant", id.ToString(), id,
            $"«{tenant.Name}» reactivada (estado resultante: {tenant.Status})",
            new { resultingStatus = tenant.Status.ToString() }, ct);

        return await GetAsync(id, ct);
    }

    public async Task<TenantDetailResponse> ExtendTrialAsync(Guid id, int days, CancellationToken ct = default)
    {
        if (days is < 1 or > 90)
            throw new BadRequestException("La extensión debe ser entre 1 y 90 días");

        Tenant tenant = await RequireAsync(id, ct);
        if (tenant.Status is TenantStatus.SUSPENDED or TenantStatus.ACTIVE or TenantStatus.PROVISIONING)
            throw new BusinessRuleException("Solo se puede extender la prueba de empresas en prueba o vencidas");

        DateTime nowUtc = PlatformTime.UtcNow();
        DateTime? previous = tenant.TrialEndsAt;
        DateTime baseDate = previous is { } prev && prev > nowUtc ? prev : nowUtc;
        tenant.TrialEndsAt = baseDate.AddDays(days);
        tenant.Status = TenantStatus.TRIAL;

        await _db.SaveChangesAsync(ct);
        _registry.Invalidate(tenant.Slug);
        _entitlements.Invalidate(tenant.Id);

        await _audit.LogAsync("tenant.extend_trial", "tenant", id.ToString(), id,
            $"Prueba de «{tenant.Name}» extendida {days} día(s)",
            new { days, previous, current = tenant.TrialEndsAt }, ct);

        return await GetAsync(id, ct);
    }

    public async Task RevokeSessionsAsync(Guid id, CancellationToken ct = default)
    {
        Tenant tenant = await RequireAsync(id, ct);
        DateTime revokedAt = PlatformTime.UtcNowSeconds();
        tenant.SessionsRevokedAt = revokedAt;
        await _db.SaveChangesAsync(ct);
        _registry.Invalidate(tenant.Slug);

        await _audit.LogAsync("tenant.revoke_sessions", "tenant", id.ToString(), id,
            $"Sesiones de «{tenant.Name}» cerradas",
            new { revokedAt }, ct);
    }

    public async Task SetUserEnabledAsync(Guid tenantId, Guid userId, bool isEnabled, CancellationToken ct = default)
    {
        Tenant tenant = await RequireAsync(tenantId, ct);
        if (tenant.Status == TenantStatus.PROVISIONING)
            throw new BusinessRuleException("La empresa todavía se está creando");

        string username;
        await using (AsyncServiceScope scope = _scopes.CreateAsyncScope())
        {
            scope.ServiceProvider.GetRequiredService<ITenantContext>().Use(tenant.ToInfo());
            var tenantDb = scope.ServiceProvider.GetRequiredService<TenantDbContext>();

            User user = await tenantDb.Users.FirstOrDefaultAsync(u => u.Id == userId, ct)
                ?? throw new NotFoundException("Usuario no encontrado en esta empresa");
            user.IsActive = isEnabled;
            username = user.Email;
            scope.ServiceProvider.GetRequiredService<VetSaas.Modules.Audit.IAuditLog>().Stage(
                isEnabled ? VetSaas.Modules.Audit.AuditEvents.UserEnabled : VetSaas.Modules.Audit.AuditEvents.UserDisabled, "user",
                user.Id.ToString(), $"Soporte ({_actor.Email}) {(isEnabled ? "activó" : "desactivó")} al usuario {user.Email}",
                after: new { active = isEnabled }, actor: new VetSaas.Modules.Audit.AuditActor(null, _actor.Email));
            await tenantDb.SaveChangesAsync(ct);
            if (!isEnabled)
                await VetSaas.Modules.Users.Application.UserSessions.RevokeAllAsync(tenantDb, userId, "user_disabled", ct);
        }

        await _audit.LogAsync(isEnabled ? "user.enable" : "user.disable", "user", userId.ToString(), tenantId,
            $"Usuario {username} de «{tenant.Name}» {(isEnabled ? "habilitado" : "deshabilitado")}",
            new { userId, username, isEnabled }, ct);
    }

    public async Task<ImpersonateTenantResponse> ImpersonateAsync(Guid tenantId, string? reason,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new BadRequestException("El motivo de impersonación es obligatorio");

        Tenant tenant = await RequireAsync(tenantId, ct);
        if (tenant.Status == TenantStatus.PROVISIONING)
            throw new BusinessRuleException("La empresa todavía se está creando");

        User target;
        Guid? branchId;
        await using (AsyncServiceScope scope = _scopes.CreateAsyncScope())
        {
            scope.ServiceProvider.GetRequiredService<ITenantContext>().Use(tenant.ToInfo());
            var tenantDb = scope.ServiceProvider.GetRequiredService<TenantDbContext>();

            target = await tenantDb.Users.AsNoTracking()
                .Include(u => u.Roles)
                .Include(u => u.Employee).ThenInclude(e => e.EmployeeBranches)
                .AsSplitQuery()
                .Where(u => u.IsActive && u.Roles.Any(r => r.Code == SystemRoles.Admin))
                .OrderBy(u => u.Id)
                .FirstOrDefaultAsync(ct)
                ?? throw new BusinessRuleException("La empresa no tiene un administrador activo");

            branchId = target.Employee.EmployeeBranches
                .Where(eb => eb.Active)
                .OrderBy(eb => eb.BranchId)
                .Select(eb => (Guid?)eb.BranchId)
                .FirstOrDefault();

            // También queda en el registro de la clínica: quién de soporte entró, como quién y por qué.
            await scope.ServiceProvider.GetRequiredService<VetSaas.Modules.Audit.IAuditLog>().WriteAsync(
                VetSaas.Modules.Audit.AuditEvents.SupportSessionStarted, "user", target.Id.ToString(),
                $"Soporte ({_actor.Email}) ingresó como {target.Email}", after: new { reason = reason.Trim() },
                branchId: branchId, actor: new VetSaas.Modules.Audit.AuditActor(null, _actor.Email), ct: ct);
        }

        List<string> roles = target.Roles.Select(r => r.Code).ToList();
        string token = _jwt.CreateImpersonationToken(new UserTokenClaims(tenant.Slug, tenant.SchemaName, target.Id,
            target.EmployeeId, target.Email, roles, RolePermissions.Effective(target.Roles), branchId), _actor.Email).Token;

        await _audit.LogAsync("impersonation.start", "tenant", tenantId.ToString(), tenantId,
            $"Soporte ingresó como {target.Email} en «{tenant.Name}»",
            new { asUserId = target.Id, asEmail = target.Email, reason = reason.Trim() }, ct);

        return new ImpersonateTenantResponse(token, tenant.Slug, $"/{tenant.Slug}/dashboard");
    }

    public async Task<PlatformDashboardResponse> GetDashboardAsync(CancellationToken ct = default)
    {
        DateTime nowUtc = PlatformTime.UtcNow();
        // Mes y días en la zona por defecto de la instalación; las marcas guardadas son UTC.
        DateTime nowLocal = _clock.Now;
        DateTime monthStart = _clock.ToUtc(new DateTime(nowLocal.Year, nowLocal.Month, 1, 0, 0, 0, DateTimeKind.Unspecified));
        DateOnly today = DateOnly.FromDateTime(nowLocal);
        DateOnly from30Date = today.AddDays(-29);
        DateTime from30 = _clock.ToUtc(from30Date.ToDateTime(TimeOnly.MinValue));

        List<Tenant> all = await _db.Tenants.AsNoTracking().ToListAsync(ct);

        Dictionary<string, int> byStatus = Enum.GetNames<TenantStatus>().ToDictionary(n => n, _ => 0);
        foreach (Tenant t in all)
            byStatus[t.EffectiveStatus(nowUtc).ToString()]++;

        int newThisMonth = all.Count(t => t.CreatedAt >= monthStart);

        List<ExpiringTrialResponse> expiring = all
            .Where(t => t.Status == TenantStatus.TRIAL && t.TrialEndsAt is { } end && end > nowUtc && end <= nowUtc.AddDays(7))
            .OrderBy(t => t.TrialEndsAt)
            .Select(t => new ExpiringTrialResponse(
                t.Id, t.Slug, t.Name, t.ContactEmail, t.TrialEndsAt!.Value,
                (int)Math.Ceiling((t.TrialEndsAt!.Value - nowUtc).TotalDays)))
            .ToList();

        Dictionary<DateOnly, int> perDay = all
            .Where(t => t.CreatedAt >= from30)
            .GroupBy(t => DateOnly.FromDateTime(_clock.ToLocal(t.CreatedAt)))
            .ToDictionary(g => g.Key, g => g.Count());

        List<SignupPointResponse> signupsLast30Days = Enumerable.Range(0, 30)
            .Select(i =>
            {
                DateOnly day = from30Date.AddDays(i);
                return new SignupPointResponse(day, perDay.GetValueOrDefault(day));
            })
            .ToList();

        List<Tenant> recentRows = all.OrderByDescending(t => t.CreatedAt).Take(5).ToList();
        List<TenantListItemResponse> recentSignups = await MapListItemsAsync(recentRows, nowUtc, ct);

        // MRR: suscripciones ACTIVE normalizadas a mensual (las anuales se prorratean entre 12).
        var activeSubs = await _db.Subscriptions.AsNoTracking()
            .Where(s => s.Status == SubscriptionStatus.ACTIVE)
            .Select(s => new { s.Cycle, s.Price })
            .ToListAsync(ct);
        decimal mrr = Math.Round(activeSubs.Sum(s => s.Cycle == BillingCycle.Yearly ? s.Price / 12m : s.Price), 2, MidpointRounding.AwayFromZero);

        Dictionary<string, int> byPlan = all
            .Where(t => TenantStatusRules.IsOperational(t.EffectiveStatus(nowUtc)))
            .GroupBy(t => t.PlanCode)
            .ToDictionary(g => g.Key, g => g.Count());

        return new PlatformDashboardResponse(
            all.Count, byStatus, newThisMonth, expiring, signupsLast30Days, recentSignups,
            mrr, "PEN", byPlan);
    }

    // ---- Helpers ----

    private async Task<Tenant> RequireAsync(Guid id, CancellationToken ct) =>
        await _db.Tenants.FirstOrDefaultAsync(t => t.Id == id, ct)
        ?? throw new NotFoundException("Empresa no encontrada");

    private async Task<List<TenantListItemResponse>> MapListItemsAsync(List<Tenant> tenants, DateTime nowUtc,
        CancellationToken ct)
    {
        var items = new List<TenantListItemResponse>(tenants.Count);
        foreach (Tenant tenant in tenants)
        {
            TenantCounts counts = await CountTenantDataAsync(tenant, ct);
            items.Add(new TenantListItemResponse(
                tenant.Id,
                tenant.Slug,
                tenant.Name,
                tenant.SchemaName,
                tenant.EffectiveStatus(nowUtc),
                tenant.Status,
                tenant.TrialEndsAt,
                tenant.Ruc,
                tenant.ContactEmail,
                tenant.ContactPhone,
                counts.Users,
                counts.Branches,
                counts.Customers,
                counts.Patients,
                tenant.CreatedAt));
        }
        return items;
    }

    private async Task<TenantCounts> CountTenantDataAsync(Tenant tenant, CancellationToken ct)
    {
        if (tenant.Status == TenantStatus.PROVISIONING)
            return new TenantCounts(0, 0, 0, 0);

        try
        {
            await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<ITenantContext>().Use(tenant.ToInfo());
            var tenantDb = scope.ServiceProvider.GetRequiredService<TenantDbContext>();

            int users = await tenantDb.Users.CountAsync(ct);
            int branches = await tenantDb.Branches.CountAsync(ct);
            int customers = await tenantDb.Customers.CountAsync(ct);
            int patients = await tenantDb.Animals.CountAsync(ct);
            return new TenantCounts(users, branches, customers, patients);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudieron leer los conteos del schema {Schema} ({Slug})",
                tenant.SchemaName, tenant.Slug);
            return new TenantCounts(0, 0, 0, 0);
        }
    }

    private async Task<string?> GetLastSuspendedPreviousStatusAsync(Guid tenantId, CancellationToken ct)
    {
        string? metadata = await _db.AuditLogs.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.Action == "tenant.suspend" && a.Metadata != null)
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => a.Metadata)
            .FirstOrDefaultAsync(ct);

        if (string.IsNullOrWhiteSpace(metadata)) return null;
        try
        {
            using JsonDocument doc = JsonDocument.Parse(metadata);
            if (doc.RootElement.TryGetProperty("previousStatus", out JsonElement prop))
                return prop.GetString();
        }
        catch (JsonException) { }
        return null;
    }

    private static string? NullIfEmpty(string s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
