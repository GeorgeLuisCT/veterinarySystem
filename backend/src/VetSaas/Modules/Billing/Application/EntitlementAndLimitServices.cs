using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using VetSaas.Modules.Billing.Domain;
using VetSaas.Modules.Platform.Application;
using VetSaas.Modules.Platform.Domain;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Tenancy;

namespace VetSaas.Modules.Billing.Application;

/// <summary>Capacidades y módulos efectivos de una clínica. Límites y cupos: -1 = ilimitado.</summary>
public sealed record Entitlements(
    string PlanCode,
    bool IsTrial,
    IReadOnlySet<string> Features,
    IReadOnlyDictionary<string, int> Limits,
    IReadOnlyDictionary<string, int> Quotas)
{
    public bool Has(string feature) => Features.Contains(feature);
    public int Limit(string resource) => Limits.GetValueOrDefault(resource, -1);
    public int Quota(string metric) => Quotas.GetValueOrDefault(metric, 0);
}

public interface IEntitlementService
{
    Task<Entitlements> GetAsync(Guid tenantId, CancellationToken ct = default);
    Task<bool> HasFeatureAsync(Guid tenantId, string feature, CancellationToken ct = default);
    Task<int> UsageAsync(Guid tenantId, string metric, CancellationToken ct = default);
    /// <summary>Lanza 403 quota_exceeded si se agotó el cupo del mes UTC actual (con 10 % de margen).</summary>
    Task AssertQuotaAsync(Guid tenantId, string metric, string what, CancellationToken ct = default);
    /// <summary>Incremento atómico del contador mensual (INSERT ... ON CONFLICT).</summary>
    Task RecordUsageAsync(Guid tenantId, string metric, int amount = 1, CancellationToken ct = default);
    void Invalidate(Guid tenantId);
}

/// <summary>
/// Calcula y cachea por 30 s los módulos activos, límites de capacidad y cupos de una clínica.
/// En prueba gratis habilita todos los módulos activos del catálogo y límites holgados (Billing:Trial:*).
/// </summary>
public sealed class EntitlementService : IEntitlementService
{
    public const int QuotaGracePercent = 10;
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(30);

    private readonly PlatformDbContext _db;
    private readonly IMemoryCache _cache;
    private readonly IConfiguration _config;
    private readonly ILogger<EntitlementService> _logger;

    public EntitlementService(PlatformDbContext db, IMemoryCache cache, IConfiguration config,
        ILogger<EntitlementService> logger)
    {
        _db = db;
        _cache = cache;
        _config = config;
        _logger = logger;
    }

    public static string CacheKey(Guid tenantId) => $"entitlements:{tenantId}";

    public async Task<Entitlements> GetAsync(Guid tenantId, CancellationToken ct = default)
    {
        if (_cache.TryGetValue(CacheKey(tenantId), out Entitlements? cached) && cached is not null)
            return cached;

        Tenant tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, ct)
            ?? throw new NotFoundException("Empresa no encontrada");
        Plan? plan = await _db.Plans.AsNoTracking().FirstOrDefaultAsync(p => p.Code == tenant.PlanCode, ct);
        List<TenantAddon> owned = await _db.TenantAddons.AsNoTracking()
            .Where(a => a.TenantId == tenantId && a.Quantity > 0)
            .ToListAsync(ct);
        List<Addon> catalog = await _db.Addons.AsNoTracking().ToListAsync(ct);
        bool isTrial = tenant.EffectiveStatus(DateTime.UtcNow) == TenantStatus.TRIAL;

        Entitlements result = Compute(plan, owned, catalog, isTrial, _config);
        if (plan is null)
            _logger.LogWarning("La empresa {TenantId} referencia un plan inexistente «{PlanCode}»: sin límites.",
                tenantId, tenant.PlanCode);

        _cache.Set(CacheKey(tenantId), result, CacheTtl);
        return result;
    }

    public static Entitlements Compute(
        Plan? plan,
        IReadOnlyCollection<TenantAddon> owned,
        IReadOnlyCollection<Addon> catalog,
        bool isTrial,
        IConfiguration config)
    {
        List<string> quotaMetrics = catalog
            .Where(a => !string.IsNullOrWhiteSpace(a.QuotaMetric))
            .Select(a => a.QuotaMetric!)
            .Distinct()
            .ToList();

        // Si el plan referenciado no existe (dato heredado), no se bloquea la operación de la clínica.
        if (plan is null)
        {
            return new Entitlements(
                "",
                isTrial,
                catalog.Where(a => a.Category == AddonCategories.Feature).Select(a => a.Code).ToHashSet(),
                CapacityResources.All.ToDictionary(r => r, _ => -1),
                quotaMetrics.ToDictionary(m => m, _ => -1));
        }

        Dictionary<string, Addon> byCode = catalog.ToDictionary(a => a.Code);
        List<(Addon Addon, int Qty)> mine = owned
            .Where(o => o.Quantity > 0 && byCode.ContainsKey(o.AddonCode))
            .Select(o => (byCode[o.AddonCode], o.Quantity))
            .ToList();

        HashSet<string> features = mine
            .Where(m => m.Addon.Category == AddonCategories.Feature)
            .Select(m => m.Addon.Code)
            .ToHashSet();

        Dictionary<string, int> limits = CapacityResources.All.ToDictionary(r => r, r =>
        {
            int included = CapacityResources.Included(plan, r);
            return included == -1 ? -1 : included + mine.Where(m => m.Addon.Resource == r).Sum(m => m.Qty);
        });

        Dictionary<string, int> quotas = quotaMetrics.ToDictionary(
            m => m,
            m => mine.Where(x => x.Addon.QuotaMetric == m).Select(x => x.Qty).DefaultIfEmpty(0).Max());

        if (isTrial)
        {
            features.UnionWith(catalog.Where(a => a.IsActive && a.Category == AddonCategories.Feature).Select(a => a.Code));
            foreach (string resource in CapacityResources.All)
            {
                if (limits[resource] != -1)
                    limits[resource] = Math.Max(limits[resource], config.GetValue($"Billing:Trial:{resource}", TrialDefault(resource)));
            }
            foreach (string metric in quotaMetrics)
                quotas[metric] = Math.Max(quotas[metric], config.GetValue($"Billing:Trial:{metric}", 200));
        }

        return new Entitlements(plan.Code, isTrial, features, limits, quotas);
    }

    public async Task<bool> HasFeatureAsync(Guid tenantId, string feature, CancellationToken ct = default) =>
        (await GetAsync(tenantId, ct)).Features.Contains(feature);

    public async Task<int> UsageAsync(Guid tenantId, string metric, CancellationToken ct = default)
    {
        string period = CurrentPeriod();
        return await _db.UsageCounters.AsNoTracking()
            .Where(u => u.TenantId == tenantId && u.Metric == metric && u.Period == period)
            .Select(u => u.Count)
            .FirstOrDefaultAsync(ct);
    }

    public async Task AssertQuotaAsync(Guid tenantId, string metric, string what, CancellationToken ct = default)
    {
        int limit = (await GetAsync(tenantId, ct)).Quota(metric);
        if (limit == -1) return;
        int used = await UsageAsync(tenantId, metric, ct);
        int hardStop = limit + (int)Math.Ceiling(limit * QuotaGracePercent / 100.0);
        if (used >= hardStop)
        {
            throw new CodedException(StatusCodes.Status403Forbidden, ErrorCodes.QuotaExceeded,
                $"Alcanzaste el cupo mensual de {what} ({used} de {limit}). Sube de nivel en Plan y facturación para continuar.");
        }
    }

    public async Task RecordUsageAsync(Guid tenantId, string metric, int amount = 1, CancellationToken ct = default)
    {
        string period = CurrentPeriod();
        DateTime now = PlatformTime.UtcNow();
        await _db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO platform.usage_counters (tenant_id, metric, period, count, updated_at)
            VALUES ({tenantId}, {metric}, {period}, {amount}, {now})
            ON CONFLICT (tenant_id, metric, period)
            DO UPDATE SET count = platform.usage_counters.count + EXCLUDED.count, updated_at = EXCLUDED.updated_at
            """, ct);
    }

    public void Invalidate(Guid tenantId) => _cache.Remove(CacheKey(tenantId));

    public static string CurrentPeriod() => DateTime.UtcNow.ToString("yyyy-MM");

    private static int TrialDefault(string resource) => resource switch
    {
        CapacityResources.Users => 20,
        CapacityResources.Branches => 3,
        _ => 0,
    };
}

public interface IPlanLimitService
{
    Task AssertCanCreateUserAsync(Guid tenantId, CancellationToken ct = default);
    Task AssertCanCreateBranchAsync(Guid tenantId, CancellationToken ct = default);
    Task<TenantSubscriptionResponse> GetTenantSubscriptionAsync(Guid tenantId, CancellationToken ct = default);
    Task AssertUsageFitsAsync(Guid tenantId, Plan plan, IReadOnlyCollection<AddonSelectionDto> selection, CancellationToken ct = default);
}

/// <summary>
/// Aplica límites de capacidad al CREAR usuarios o sucursales (403 plan_limit). Lo existente nunca se bloquea.
/// También construye el resumen comercial de la clínica (estado, módulos, límites, uso real y cotización de renovación).
/// </summary>
public sealed class PlanLimitService : IPlanLimitService
{
    private readonly PlatformDbContext _platformDb;
    private readonly IEntitlementService _entitlements;
    private readonly IServiceScopeFactory _scopes;

    public PlanLimitService(PlatformDbContext platformDb, IEntitlementService entitlements, IServiceScopeFactory scopes)
    {
        _platformDb = platformDb;
        _entitlements = entitlements;
        _scopes = scopes;
    }

    public Task AssertCanCreateUserAsync(Guid tenantId, CancellationToken ct = default) =>
        AssertBelowLimitAsync(tenantId, CapacityResources.Users, CountActiveUsersAsync, "usuarios activos", ct);

    public Task AssertCanCreateBranchAsync(Guid tenantId, CancellationToken ct = default) =>
        AssertBelowLimitAsync(tenantId, CapacityResources.Branches, CountBranchesAsync, "sucursal(es)", ct);

    public async Task<TenantSubscriptionResponse> GetTenantSubscriptionAsync(Guid tenantId, CancellationToken ct = default)
    {
        Tenant tenant = await _platformDb.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, ct)
            ?? throw new NotFoundException("Empresa no encontrada");
        Plan? plan = await _platformDb.Plans.AsNoTracking().FirstOrDefaultAsync(p => p.Code == tenant.PlanCode, ct);
        Entitlements ent = await _entitlements.GetAsync(tenantId, ct);
        Subscription? sub = await _platformDb.Subscriptions.AsNoTracking()
            .FirstOrDefaultAsync(s => s.TenantId == tenantId && s.Status == SubscriptionStatus.ACTIVE, ct);
        List<Addon> catalog = await _platformDb.Addons.AsNoTracking().ToListAsync(ct);
        List<TenantAddon> owned = await _platformDb.TenantAddons.AsNoTracking()
            .Where(a => a.TenantId == tenantId)
            .ToListAsync(ct);

        List<TenantAddonDto> addons = owned
            .Select(o => (Owned: o, Addon: catalog.FirstOrDefault(a => a.Code == o.AddonCode)))
            .Where(x => x.Addon is not null && (x.Owned.Quantity > 0 || x.Owned.PendingQuantity > 0))
            .OrderBy(x => x.Addon!.SortOrder)
            .Select(x => new TenantAddonDto(
                x.Addon!.Code,
                x.Addon.Name,
                x.Addon.Category,
                x.Owned.Quantity,
                x.Owned.PendingQuantity,
                x.Addon.UnitLabel))
            .ToList();

        QuoteDto? renewalQuote = null;
        if (plan is not null)
        {
            IEnumerable<AddonSelectionDto> nextSelection = owned
                .Select(o => new AddonSelectionDto(o.AddonCode, o.PendingQuantity ?? o.Quantity));
            HashSet<string> keep = owned.Select(o => o.AddonCode).ToHashSet();
            try
            {
                renewalQuote = PricingCalculator.Quote(plan, catalog, nextSelection, sub?.Cycle ?? BillingCycle.Monthly, keep).Quote;
            }
            catch (BadRequestException)
            {
                renewalQuote = null;
            }
        }

        List<QuotaUsageDto> quotas = [];
        foreach (string metric in ent.Quotas.Keys.Order())
            quotas.Add(new QuotaUsageDto(metric, await _entitlements.UsageAsync(tenantId, metric, ct), ent.Quota(metric)));

        (int usersCount, int branchesCount) = await CountTenantUsageAsync(tenant, ct);
        TenantStatus effectiveStatus = tenant.EffectiveStatus(DateTime.UtcNow);

        return new TenantSubscriptionResponse(
            effectiveStatus.ToString(),
            tenant.PlanCode,
            plan?.Name ?? tenant.PlanCode,
            tenant.TrialEndsAt,
            tenant.RenewsAt,
            ent.IsTrial,
            [.. ent.Features.Order()],
            addons,
            new UsageItemDto(usersCount, ent.Limit(CapacityResources.Users)),
            new UsageItemDto(branchesCount, ent.Limit(CapacityResources.Branches)),
            quotas,
            sub is null ? null : SubscriptionMapper.ToDto(sub),
            renewalQuote);
    }

    public async Task AssertUsageFitsAsync(Guid tenantId, Plan plan, IReadOnlyCollection<AddonSelectionDto> selection,
        CancellationToken ct = default)
    {
        Tenant tenant = await _platformDb.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, ct)
            ?? throw new NotFoundException("Empresa no encontrada");
        List<Addon> capacityCatalog = await _platformDb.Addons.AsNoTracking()
            .Where(a => a.Category == AddonCategories.Capacity)
            .ToListAsync(ct);

        int LimitFor(string resource)
        {
            int included = CapacityResources.Included(plan, resource);
            return included == -1
                ? -1
                : included + selection
                    .Where(s => capacityCatalog.Any(a => a.Code == s.Code && a.Resource == resource))
                    .Sum(s => s.Quantity);
        }

        (int usedUsers, int usedBranches) = await CountTenantUsageAsync(tenant, ct);

        int usersLimit = LimitFor(CapacityResources.Users);
        if (usersLimit != -1 && usedUsers > usersLimit)
        {
            throw new BusinessRuleException(
                $"La clínica usa {usedUsers} usuarios activos y la configuración elegida permite {usersLimit}. Agrega capacidad o reduce el uso antes de continuar.");
        }

        int branchesLimit = LimitFor(CapacityResources.Branches);
        if (branchesLimit != -1 && usedBranches > branchesLimit)
        {
            throw new BusinessRuleException(
                $"La clínica usa {usedBranches} sucursal(es) y la configuración elegida permite {branchesLimit}. Agrega capacidad o reduce el uso antes de continuar.");
        }
    }

    private async Task AssertBelowLimitAsync(
        Guid tenantId,
        string resource,
        Func<Tenant, CancellationToken, Task<int>> counter,
        string what,
        CancellationToken ct)
    {
        Entitlements ent = await _entitlements.GetAsync(tenantId, ct);
        int limit = ent.Limit(resource);
        if (limit == -1) return;

        Tenant tenant = await _platformDb.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, ct)
            ?? throw new NotFoundException("Empresa no encontrada");

        int current = await counter(tenant, ct);
        if (current >= limit)
        {
            string message = ent.IsTrial
                ? $"La prueba gratis permite hasta {limit} {what}. Activa tu plan para agregar más."
                : $"Tu plan permite hasta {limit} {what}. Agrega más capacidad en Plan y facturación.";
            throw new CodedException(StatusCodes.Status403Forbidden, ErrorCodes.PlanLimit, message);
        }
    }

    private async Task<int> CountActiveUsersAsync(Tenant tenant, CancellationToken ct) =>
        (await CountTenantUsageAsync(tenant, ct)).Users;

    private async Task<int> CountBranchesAsync(Tenant tenant, CancellationToken ct) =>
        (await CountTenantUsageAsync(tenant, ct)).Branches;

    private async Task<(int Users, int Branches)> CountTenantUsageAsync(Tenant tenant, CancellationToken ct)
    {
        if (tenant.Status == TenantStatus.PROVISIONING) return (0, 0);

        await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<ITenantContext>().Use(tenant.ToInfo());
        var tenantDb = scope.ServiceProvider.GetRequiredService<TenantDbContext>();

        int users = await tenantDb.Users.CountAsync(u => u.IsActive, ct);
        int branches = await tenantDb.Branches.CountAsync(ct);
        return (users, branches);
    }
}

public static class SubscriptionMapper
{
    public static SubscriptionDto ToDto(Subscription s) => new(
        s.Id,
        s.PlanCode,
        s.Cycle.ToString(),
        s.Status.ToString(),
        s.Price,
        s.Currency,
        s.StartedAt,
        s.CurrentPeriodEnd,
        s.EndedAt,
        s.Source,
        s.EndReason,
        s.CancelAtPeriodEnd,
        [.. s.Items.Select(i => new SubscriptionItemDto(i.Code, i.Name, i.Quantity, i.Monthly))]);
}
