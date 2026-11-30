using System.Text.RegularExpressions;

namespace VetSaas.Shared.Infrastructure.Tenancy;

/// <summary>
/// Estado guardado de la empresa. El que manda es el <b>efectivo</b> (<see cref="TenantStatusRules.Effective"/>): una prueba
/// gratis vencida ya es <see cref="EXPIRED"/> aunque el job todavía no la haya pasado.
/// </summary>
public enum TenantStatus
{
    /// <summary>Se está creando su schema; todavía no admite sesiones.</summary>
    PROVISIONING,
    /// <summary>Prueba gratis hasta <c>TrialEndsAt</c>.</summary>
    TRIAL,
    /// <summary>Con suscripción vigente (o activada a mano por la plataforma).</summary>
    ACTIVE,
    /// <summary>Prueba o suscripción vencida: solo el administrador entra, y solo para pagar.</summary>
    EXPIRED,
    /// <summary>Suspendida por la plataforma: nadie de la empresa puede entrar.</summary>
    SUSPENDED,
    /// <summary>Canceló y terminó su período pagado: igual que vencida.</summary>
    CANCELLED,
}

/// <summary>Empresa (tenant) ya resuelta: su identificador público (slug) y el schema de PostgreSQL donde viven sus datos.</summary>
public sealed record TenantInfo(Guid Id, string Slug, string Name, string Schema, TenantStatus Status,
    DateTime? TrialEndsAt = null, DateTime? SessionsRevokedAt = null)
{
    /// <summary>Estado efectivo a la fecha (UTC).</summary>
    public TenantStatus EffectiveStatus(DateTime utcNow) => TenantStatusRules.Effective(Status, TrialEndsAt, utcNow);
}

public static class TenantStatusRules
{
    public static TenantStatus Effective(TenantStatus stored, DateTime? trialEndsAt, DateTime utcNow) =>
        stored == TenantStatus.TRIAL && trialEndsAt is not null && trialEndsAt.Value <= utcNow ? TenantStatus.EXPIRED : stored;

    /// <summary>Trabaja con normalidad: prueba gratis o suscripción vigente.</summary>
    public static bool IsOperational(TenantStatus effective) => effective is TenantStatus.TRIAL or TenantStatus.ACTIVE;

    /// <summary>Vencida o cancelada: el administrador puede entrar para regularizar el pago; el resto del personal no.</summary>
    public static bool IsLocked(TenantStatus effective) => effective is TenantStatus.EXPIRED or TenantStatus.CANCELLED;
}

/// <summary>
/// Empresa de la petición en curso. Los datos de negocio NO llevan columna de empresa: el aislamiento es el schema,
/// así que sin empresa resuelta no se puede abrir una conexión de negocio (ver <see cref="Schema"/>).
/// </summary>
public interface ITenantContext
{
    TenantInfo? Current { get; }
    bool HasTenant { get; }
    /// <summary>Schema de la empresa actual. Lanza si no hay empresa: nunca se cae por omisión en otro schema.</summary>
    string Schema { get; }
    void Use(TenantInfo tenant);
}

public sealed class TenantContext : ITenantContext
{
    public TenantInfo? Current { get; private set; }
    public bool HasTenant => Current is not null;

    public string Schema => Current?.Schema
        ?? throw new InvalidOperationException("No hay una empresa resuelta para esta operación; no se puede acceder a datos de negocio.");

    public void Use(TenantInfo tenant)
    {
        TenantSchema.EnsureValid(tenant.Schema);
        Current = tenant;
    }
}

public static partial class TenantSchema
{
    public const string Prefix = "t_";

    [GeneratedRegex("^[a-z][a-z0-9_]{0,62}$")]
    private static partial Regex ValidName();

    [GeneratedRegex("^[a-z][a-z0-9-]{1,38}[a-z0-9]$")]
    private static partial Regex ValidSlug();

    /// <summary>El nombre del schema se concatena en SQL (SET search_path / CREATE SCHEMA): solo se aceptan identificadores simples.</summary>
    public static void EnsureValid(string schema)
    {
        if (!ValidName().IsMatch(schema) || !schema.StartsWith(Prefix, StringComparison.Ordinal))
            throw new InvalidOperationException($"Nombre de schema de empresa inválido: '{schema}'.");
    }

    /// <summary>
    /// La empresa es el primer segmento de la URL (<c>vet-app.gaedet.com/&lt;empresa&gt;</c>, ADR 0002): estos nombres chocan con
    /// rutas de la app o están apartados. La misma lista vive en el frontend (<c>services/tenant.ts</c>).
    /// </summary>
    public static readonly IReadOnlySet<string> ReservedSlugs = new HashSet<string>(StringComparer.Ordinal)
    {
        "api", "app", "admin", "login", "logout", "registro", "signup", "dashboard", "landing", "static", "public",
        "assets", "images", "favicon", "robots", "sitemap", "www", "demo", "soporte", "help", "status",
    };

    public static bool IsValidSlug(string slug) => ValidSlug().IsMatch(slug);

    public static bool IsReservedSlug(string slug) => ReservedSlugs.Contains(slug);

    /// <summary>Schema de una empresa a partir de su slug: «mi-clinica» → «t_mi_clinica».</summary>
    public static string FromSlug(string slug) => Prefix + slug.Replace('-', '_');
}
