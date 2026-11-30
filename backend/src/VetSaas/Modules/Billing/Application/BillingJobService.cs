using Microsoft.EntityFrameworkCore;
using VetSaas.Modules.Billing.Domain;
using VetSaas.Modules.Platform.Application;
using VetSaas.Modules.Platform.Domain;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Tenancy;

namespace VetSaas.Modules.Billing.Application;

/// <summary>Estado en memoria de la última ejecución del job de facturación (lo muestra GET /api/platform/system).</summary>
public sealed class BillingJobState
{
    public DateTime? LastRunAt { get; set; }
    public BillingJobResultDto? LastResult { get; set; }
}

public interface IBillingJobService
{
    Task<BillingJobResultDto> RunAsync(CancellationToken ct = default);
}

/// <summary>
/// Transiciones de estado por tiempo:
///  1) Prueba gratis vencida → EXPIRED.
///  2) Período pagado terminado → aplica bajas programadas de módulos; si cancelada → CANCELLED;
///     si sin pago pasada la gracia (Billing:GraceDays = 3) → EXPIRED.
/// Invalida el registro de empresas y los entitlements de todas las clínicas afectadas.
/// </summary>
public sealed class BillingJobService : IBillingJobService
{
    private readonly PlatformDbContext _db;
    private readonly ITenantRegistry _registry;
    private readonly IEntitlementService _entitlements;
    private readonly IConfiguration _config;
    private readonly BillingJobState _state;
    private readonly ILogger<BillingJobService> _logger;

    public BillingJobService(
        PlatformDbContext db,
        ITenantRegistry registry,
        IEntitlementService entitlements,
        IConfiguration config,
        BillingJobState state,
        ILogger<BillingJobService> logger)
    {
        _db = db;
        _registry = registry;
        _entitlements = entitlements;
        _config = config;
        _state = state;
        _logger = logger;
    }

    public async Task<BillingJobResultDto> RunAsync(CancellationToken ct = default)
    {
        DateTime now = PlatformTime.UtcNow();
        int graceDays = Math.Max(0, _config.GetValue("Billing:GraceDays", 3));
        Dictionary<Guid, string> touched = [];

        // 1) Pruebas gratis vencidas → EXPIRED
        List<Tenant> expiredTrials = await _db.Tenants
            .Where(t => t.Status == TenantStatus.TRIAL && t.TrialEndsAt != null && t.TrialEndsAt <= now)
            .ToListAsync(ct);

        foreach (Tenant tenant in expiredTrials)
        {
            tenant.Status = TenantStatus.EXPIRED;
            touched[tenant.Id] = tenant.Slug;
        }

        // 2) Suscripciones cuyo período terminó
        List<Subscription> dueSubs = await _db.Subscriptions
            .Where(s => s.Status == SubscriptionStatus.ACTIVE && s.CurrentPeriodEnd <= now)
            .ToListAsync(ct);

        int cancelled = 0;
        int lapsed = 0;
        int addonsApplied = 0;

        foreach (Subscription sub in dueSubs)
        {
            Tenant? tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == sub.TenantId, ct);
            if (tenant is null) continue;

            // Al terminar el período pagado se aplican las bajas o reducciones programadas.
            List<TenantAddon> pendingAddons = await _db.TenantAddons
                .Where(a => a.TenantId == tenant.Id && a.PendingQuantity != null)
                .ToListAsync(ct);

            foreach (TenantAddon addon in pendingAddons)
            {
                if (addon.PendingQuantity <= 0)
                {
                    _db.TenantAddons.Remove(addon);
                }
                else
                {
                    addon.Quantity = addon.PendingQuantity!.Value;
                    addon.PendingQuantity = null;
                    addon.UpdatedAt = now;
                }
                addonsApplied++;
                touched[tenant.Id] = tenant.Slug;
            }

            if (sub.CancelAtPeriodEnd)
            {
                sub.Status = SubscriptionStatus.ENDED;
                sub.EndedAt = now;
                sub.EndReason = "cancelled";
                if (tenant.Status != TenantStatus.SUSPENDED)
                {
                    tenant.Status = TenantStatus.CANCELLED;
                    tenant.RenewsAt = null;
                }
                cancelled++;
                touched[tenant.Id] = tenant.Slug;
            }
            else if (sub.CurrentPeriodEnd.AddDays(graceDays) <= now)
            {
                sub.Status = SubscriptionStatus.ENDED;
                sub.EndedAt = now;
                sub.EndReason = "unpaid";
                if (tenant.Status != TenantStatus.SUSPENDED)
                    tenant.Status = TenantStatus.EXPIRED;
                lapsed++;
                touched[tenant.Id] = tenant.Slug;
            }
        }

        await _db.SaveChangesAsync(ct);

        foreach ((Guid id, string slug) in touched)
        {
            _registry.Invalidate(slug);
            _entitlements.Invalidate(id);
        }

        var result = new BillingJobResultDto(expiredTrials.Count, cancelled, lapsed, addonsApplied);
        _state.LastRunAt = now;
        _state.LastResult = result;

        _logger.LogInformation(
            "Job de facturación ejecutado: {Trials} prueba(s) vencida(s), {Cancelled} cancelada(s), {Lapsed} impago(s), {Addons} baja(s) aplicada(s).",
            result.TrialsExpired, result.SubscriptionsCancelled, result.SubscriptionsLapsed, result.AddonsApplied);

        return result;
    }
}

/// <summary>Ejecuta <see cref="IBillingJobService"/> en segundo plano cada 6 horas si Billing:JobEnabled es true.</summary>
public sealed class BillingBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IConfiguration _config;
    private readonly ILogger<BillingBackgroundService> _logger;

    public BillingBackgroundService(IServiceScopeFactory scopes, IConfiguration config,
        ILogger<BillingBackgroundService> logger)
    {
        _scopes = scopes;
        _config = config;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_config.GetValue("Billing:JobEnabled", true)) return;

        try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<IBillingJobService>().RunAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Error al ejecutar el job de facturación.");
            }

            try { await Task.Delay(TimeSpan.FromHours(6), stoppingToken); }
            catch (OperationCanceledException) { return; }
        }
    }
}
