namespace VetSaas.Shared.Infrastructure.Time;

/// <summary>
/// Reloj de la PLATAFORMA (panel del superadmin, alta de empresas, facturación de suscripciones): zona por defecto de la instalación
/// (<c>App:TimeZone</c>, America/Lima). Para «hoy» y «ahora» de una clínica usar <see cref="IBranchClock"/>, que respeta la zona de cada
/// sucursal (ADR 0003 §5).
/// </summary>
public interface IClock
{
    /// <summary>Fecha y hora actual en la zona por defecto (Kind = Unspecified).</summary>
    DateTime Now { get; }
    DateOnly Today { get; }
    DateTime UtcNow { get; }
    /// <summary>Hora de pared de la zona por defecto → UTC (valores ya UTC o locales se normalizan).</summary>
    DateTime ToUtc(DateTime local);
    /// <summary>Instante UTC → hora de pared de la zona por defecto.</summary>
    DateTime ToLocal(DateTime utc);
}

public sealed class SystemClock : IClock
{
    private readonly TimeZoneInfo _zone;
    private readonly TimeProvider _time;

    public SystemClock(IConfiguration configuration, TimeProvider time)
    {
        _zone = TimeZones.Find(configuration[TimeZones.ConfigKey]) ?? TimeZones.Default;
        _time = time;
    }

    public DateTime UtcNow => _time.GetUtcNow().UtcDateTime;

    public DateTime Now => DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(UtcNow, _zone), DateTimeKind.Unspecified);

    public DateOnly Today => DateOnly.FromDateTime(Now);

    public DateTime ToUtc(DateTime local) => local.Kind switch
    {
        DateTimeKind.Utc => local,
        DateTimeKind.Local => local.ToUniversalTime(),
        _ => TimeZoneInfo.ConvertTimeToUtc(local, _zone),
    };

    public DateTime ToLocal(DateTime utc) =>
        DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(ToUtc(utc), _zone), DateTimeKind.Unspecified);
}

public static class TimeZones
{
    public const string DefaultId = "America/Lima";
    public const string ConfigKey = "App:TimeZone";

    public static TimeZoneInfo Default { get; } = TimeZoneInfo.FindSystemTimeZoneById(DefaultId);

    /// <summary>Zona IANA por id; null si está vacía o no existe en el sistema.</summary>
    public static TimeZoneInfo? Find(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        return TimeZoneInfo.TryFindSystemTimeZoneById(id.Trim(), out TimeZoneInfo? zone) ? zone : null;
    }

    public static bool IsValid(string? id) => Find(id) is not null;
}
