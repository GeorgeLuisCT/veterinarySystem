using System.Diagnostics;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using VetSaas.Modules.Billing.Application;
using VetSaas.Modules.Platform.Domain;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Tenancy;

namespace VetSaas.Modules.Platform.Application;

public sealed record TenantMigrationStatusResponse(
    Guid TenantId,
    string Slug,
    string Name,
    string Schema,
    string? LastMigration,
    string Status,
    string? Error);

public sealed record PlatformSystemStatusResponse(
    string Version,
    string Environment,
    DateTime ServerTime,
    long UptimeSeconds,
    bool DatabaseConnected,
    long DatabaseLatencyMs,
    int PlatformAppliedMigrations,
    List<string> PlatformPendingMigrations,
    string? LatestTenantMigration,
    List<TenantMigrationStatusResponse> Tenants,
    DateTime? BillingJobLastRunAt,
    BillingJobResultDto? BillingJobLastResult,
    bool BillingJobEnabled,
    bool SimulatedPaymentsEnabled);

public interface IPlatformSystemService
{
    Task<PlatformSystemStatusResponse> GetStatusAsync(CancellationToken ct = default);
}

public sealed class PlatformSystemService : IPlatformSystemService
{
    private static readonly DateTime StartedAt = Process.GetCurrentProcess().StartTime.ToUniversalTime();

    private readonly PlatformDbContext _db;
    private readonly IServiceScopeFactory _scopes;
    private readonly IHostEnvironment _env;
    private readonly BillingJobState _jobState;
    private readonly IConfiguration _config;

    public PlatformSystemService(PlatformDbContext db, IServiceScopeFactory scopes, IHostEnvironment env,
        BillingJobState jobState, IConfiguration config)
    {
        _db = db;
        _scopes = scopes;
        _env = env;
        _jobState = jobState;
        _config = config;
    }

    public async Task<PlatformSystemStatusResponse> GetStatusAsync(CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        bool connected = await _db.Database.CanConnectAsync(ct);
        sw.Stop();

        List<string> platformApplied = connected
            ? (await _db.Database.GetAppliedMigrationsAsync(ct)).ToList()
            : [];
        List<string> platformPending = connected
            ? (await _db.Database.GetPendingMigrationsAsync(ct)).ToList()
            : [];

        string? latestTenantMigration;
        await using (AsyncServiceScope designScope = _scopes.CreateAsyncScope())
        {
            var tenantDb = designScope.ServiceProvider.GetRequiredService<TenantDbContext>();
            latestTenantMigration = tenantDb.Database.GetMigrations().LastOrDefault();
        }

        List<TenantMigrationStatusResponse> tenantStatuses = [];
        if (connected)
        {
            List<Tenant> tenants = await _db.Tenants.AsNoTracking().OrderBy(t => t.Name).ToListAsync(ct);
            foreach (Tenant tenant in tenants)
            {
                tenantStatuses.Add(await InspectTenantMigrationAsync(tenant, latestTenantMigration, ct));
            }
        }

        return new PlatformSystemStatusResponse(
            Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "dev",
            _env.EnvironmentName,
            PlatformTime.UtcNow(),
            (long)(DateTime.UtcNow - StartedAt).TotalSeconds,
            connected,
            sw.ElapsedMilliseconds,
            platformApplied.Count,
            platformPending,
            latestTenantMigration,
            tenantStatuses,
            _jobState.LastRunAt,
            _jobState.LastResult,
            _config.GetValue("Billing:JobEnabled", true),
            _config.GetValue("Billing:SimulatedPayments", true));
    }

    private async Task<TenantMigrationStatusResponse> InspectTenantMigrationAsync(Tenant tenant,
        string? latestTenantMigration, CancellationToken ct)
    {
        if (tenant.Status == TenantStatus.PROVISIONING)
        {
            return new TenantMigrationStatusResponse(
                tenant.Id, tenant.Slug, tenant.Name, tenant.SchemaName, null, "Pending", null);
        }

        try
        {
            await using AsyncServiceScope scope = _scopes.CreateAsyncScope();
            scope.ServiceProvider.GetRequiredService<ITenantContext>().Use(tenant.ToInfo());
            var tenantDb = scope.ServiceProvider.GetRequiredService<TenantDbContext>();

            IEnumerable<string> applied = await tenantDb.Database.GetAppliedMigrationsAsync(ct);
            string? last = applied.LastOrDefault();
            string status = last is not null && last == latestTenantMigration ? "UpToDate" : "Pending";

            return new TenantMigrationStatusResponse(
                tenant.Id, tenant.Slug, tenant.Name, tenant.SchemaName, last, status, null);
        }
        catch (Exception ex)
        {
            return new TenantMigrationStatusResponse(
                tenant.Id, tenant.Slug, tenant.Name, tenant.SchemaName, null, "Error", ex.Message);
        }
    }
}
