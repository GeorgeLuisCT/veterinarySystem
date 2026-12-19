using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Security;
using VetSaas.Shared.Infrastructure.Tenancy;

namespace VetSaas.Shared.Infrastructure.Time;

/// <summary>
/// «Ahora» y «hoy» de una clínica en la ZONA HORARIA DE LA SUCURSAL (ADR 0003 §5). Nunca calcular el día con
/// <c>DateTime.UtcNow.Date</c>, <c>DateTime.Today</c> ni la hora del servidor: usar esta interfaz.
/// Las fechas de negocio de la clínica se guardan como hora «de pared» de su sucursal (ver docs/zona-horaria.md).
/// Sin sucursal (sesión «todas las sucursales», portal público sin sucursal) se usa la zona por defecto (App:TimeZone).
/// </summary>
public interface IBranchClock
{
    DateTime UtcNow { get; }
    /// <summary>Sucursal de la sesión (claim branchId); null si no eligió ninguna.</summary>
    long? CurrentBranchId { get; }
    TimeZoneInfo ZoneOf(long? branchId);
    /// <summary>Hora de pared actual en la sucursal (Kind = Unspecified).</summary>
    DateTime NowIn(long? branchId);
    DateOnly TodayIn(long? branchId);
    /// <summary>Instante UTC de una hora de pared de la sucursal (p. ej. el inicio de un día para filtrar columnas en UTC).</summary>
    DateTime ToUtc(DateTime local, long? branchId);
    /// <summary>Hora de pared de la sucursal de la sesión.</summary>
    DateTime Now { get; }
    DateOnly Today { get; }
}

/// <summary>De dónde sale la zona de cada sucursal (la base, con caché; en pruebas, un diccionario).</summary>
public interface IBranchTimeZoneSource
{
    string? ZoneIdOf(long branchId);
}

public sealed class BranchClock : IBranchClock
{
    private readonly TimeProvider _time;
    private readonly IBranchTimeZoneSource _zones;
    private readonly ICurrentUser? _user;
    private readonly TimeZoneInfo _default;

    public BranchClock(TimeProvider time, IBranchTimeZoneSource zones, IConfiguration configuration, ICurrentUser? user = null)
    {
        _time = time;
        _zones = zones;
        _user = user;
        _default = TimeZones.Find(configuration[TimeZones.ConfigKey]) ?? TimeZones.Default;
    }

    public DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

    public long? CurrentBranchId => _user?.BranchId is > 0 ? _user.BranchId : null;

    public TimeZoneInfo ZoneOf(long? branchId) =>
        branchId is > 0 ? TimeZones.Find(_zones.ZoneIdOf(branchId.Value)) ?? _default : _default;

    public DateTime NowIn(long? branchId) =>
        DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(UtcNow, ZoneOf(branchId)), DateTimeKind.Unspecified);

    public DateOnly TodayIn(long? branchId) => DateOnly.FromDateTime(NowIn(branchId));

    public DateTime ToUtc(DateTime local, long? branchId) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), ZoneOf(branchId));

    public DateTime Now => NowIn(CurrentBranchId);

    public DateOnly Today => TodayIn(CurrentBranchId);
}

/// <summary>Zona de cada sucursal leída de <c>branches.time_zone</c> del schema de la clínica, con caché de 5 minutos.</summary>
public sealed class DbBranchTimeZoneSource : IBranchTimeZoneSource
{
    private static readonly TimeSpan CacheTime = TimeSpan.FromMinutes(5);
    private readonly IMemoryCache _cache;
    private readonly ITenantContext _tenant;
    private readonly IServiceProvider _services;

    public DbBranchTimeZoneSource(IMemoryCache cache, ITenantContext tenant, IServiceProvider services)
    {
        _cache = cache;
        _tenant = tenant;
        _services = services;
    }

    public static string CacheKey(string schema, long branchId) => $"tz:{schema}:{branchId}";

    public string? ZoneIdOf(long branchId)
    {
        if (!_tenant.HasTenant) return null;
        string key = CacheKey(_tenant.Schema, branchId);
        return _cache.GetOrCreate(key, entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheTime;
            // El DbContext de la petición: si hay una transacción abierta, la consulta va en la misma conexión.
            var db = _services.GetRequiredService<TenantDbContext>();
            return db.Branches.AsNoTracking().Where(b => b.Id == branchId).Select(b => b.TimeZone).FirstOrDefault();
        });
    }

    public static void Invalidate(IMemoryCache cache, string schema, long branchId) => cache.Remove(CacheKey(schema, branchId));
}
