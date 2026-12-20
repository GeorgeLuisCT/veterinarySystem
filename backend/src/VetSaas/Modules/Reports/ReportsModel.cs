using VetSaas.Shared.Infrastructure.Time;
using System.Globalization;
using HotChocolate;
using HotChocolate.Types;

namespace VetSaas.Modules.Reports;

// Tipos GraphQL equivalentes a resources/graphql/reporting.graphqls del backend Java.

public enum ReportModule
{
    SALES, INVENTORY, FINANCE, CLINIC, FIELDWORK, CASHBOX, CUSTOMERS, ANIMALS, EMPLOYEES, BRANCHES, USERS, PUBLIC_PORTAL,
}

public sealed class ReportFiltersInput
{
    public string? From { get; set; }
    public string? To { get; set; }
    [GraphQLType(typeof(ListType<NonNullType<IdType>>))] public List<string>? BranchIds { get; set; }
    [GraphQLType(typeof(ListType<NonNullType<IdType>>))] public List<string>? EmployeeIds { get; set; }
    [GraphQLType(typeof(ListType<NonNullType<IdType>>))] public List<string>? CustomerIds { get; set; }
    [GraphQLType(typeof(ListType<NonNullType<IdType>>))] public List<string>? AnimalIds { get; set; }
    [GraphQLType(typeof(ListType<NonNullType<IdType>>))] public List<string>? ZoneIds { get; set; }
    public List<string>? Statuses { get; set; }
    public List<string>? Species { get; set; }
    public List<ReportModule>? Modules { get; set; }
    public bool? IncludeVoided { get; set; }
    public string? Search { get; set; }
}

public sealed class ReportFilterState
{
    public string? From { get; init; }
    public string? To { get; init; }
    [GraphQLType(typeof(ListType<NonNullType<IdType>>))] public List<string> BranchIds { get; init; } = new();
    [GraphQLType(typeof(ListType<NonNullType<IdType>>))] public List<string> EmployeeIds { get; init; } = new();
    [GraphQLType(typeof(ListType<NonNullType<IdType>>))] public List<string> CustomerIds { get; init; } = new();
    [GraphQLType(typeof(ListType<NonNullType<IdType>>))] public List<string> AnimalIds { get; init; } = new();
    [GraphQLType(typeof(ListType<NonNullType<IdType>>))] public List<string> ZoneIds { get; init; } = new();
    public List<string>? Statuses { get; init; }
    public List<string>? Species { get; init; }
    public List<ReportModule>? Modules { get; init; }
    public bool? IncludeVoided { get; init; }
    public string? Search { get; init; }
}

public sealed class ReportMetric
{
    public string Key { get; init; } = null!;
    public string Label { get; init; } = null!;
    public double? Value { get; init; }
    public string? FormattedValue { get; init; }
    public string? Unit { get; init; }
    public double? Trend { get; init; }
    public string? TrendLabel { get; init; }
}

[GraphQLName("KeyValuePair")]
public sealed record ReportKeyValue(string Key, string Value);

public sealed class ReportBreakdownItem
{
    public string Key { get; init; } = null!;
    public string Label { get; init; } = null!;
    public double? Value { get; init; }
    public string? FormattedValue { get; init; }
    public string? Unit { get; init; }
    public double? Percentage { get; init; }
    public double? Trend { get; init; }
    public List<ReportKeyValue> Metadata { get; init; } = new();
}

public sealed class ReportBreakdownGroup
{
    public string Key { get; init; } = null!;
    public string Title { get; init; } = null!;
    public string? Subtitle { get; init; }
    public List<ReportBreakdownItem> Items { get; init; } = new();
}

public sealed record ReportSeriesPoint(string Key, string Label, double Value);

public sealed class ReportCollection
{
    public ReportModule Module { get; init; }
    public string Title { get; init; } = null!;
    public string? Description { get; init; }
    public List<ReportMetric> Metrics { get; init; } = new();
    public List<ReportBreakdownGroup> Breakdowns { get; init; } = new();
    public List<ReportSeriesPoint> Timeline { get; init; } = new();
}

public sealed class ReportsDashboard
{
    public string GeneratedAt { get; init; } = null!;
    public ReportFilterState Filters { get; init; } = null!;
    public List<ReportCollection> Collections { get; init; } = new();
}

/// <summary>Filtros normalizados (equivalente a ReportFilters de Java).</summary>
public sealed class ReportFilters
{
    /// <summary>Inicio del primer día del filtro, hora de pared de la zona del reporte (lo que se devuelve en el estado).</summary>
    public DateTime From { get; private init; }
    /// <summary>Último instante del último día, hora de pared de la zona del reporte.</summary>
    public DateTime To { get; private init; }
    /// <summary>Inicio del primer día en UTC (para comparar con columnas <c>timestamptz</c>).</summary>
    public DateTime FromUtc { get; private init; }
    /// <summary>Inicio del día siguiente al último, en UTC (límite exclusivo).</summary>
    public DateTime ToUtcExclusive { get; private init; }
    /// <summary>Zona IANA con la que se agrupan los días (la de la sucursal de la sesión o la por defecto).</summary>
    public string TimeZoneId { get; private init; } = TimeZones.DefaultId;
    /// <summary>«Hoy» en la zona de la sucursal de la sesión (edades, vencimientos); nunca CURRENT_DATE del servidor.</summary>
    public DateOnly Today { get; private init; }
    /// <summary>Sucursales del reporte; vacío = toda la clínica. Lo fija <see cref="ReportsService"/> con el alcance del usuario.</summary>
    public Guid[] BranchIds { get; private set; } = Array.Empty<Guid>();
    public Guid[] EmployeeIds { get; private init; } = Array.Empty<Guid>();
    public Guid[] CustomerIds { get; private init; } = Array.Empty<Guid>();
    public Guid[] AnimalIds { get; private init; } = Array.Empty<Guid>();
    public Guid[] ZoneIds { get; private init; } = Array.Empty<Guid>();
    public string[] Statuses { get; private init; } = Array.Empty<string>();
    public string[] Species { get; private init; } = Array.Empty<string>();
    public IReadOnlyCollection<ReportModule> Modules { get; private init; } = Enum.GetValues<ReportModule>();
    public bool IncludeVoided { get; private init; }
    public string? Search { get; private init; }

    public bool Includes(ReportModule module) => Modules.Count == 0 || Modules.Contains(module);

    /// <summary>Aplica el alcance por sucursal ya resuelto (ids del filtro; vacío = toda la clínica).</summary>
    public ReportFilters WithBranches(Guid[] branchIds)
    {
        BranchIds = branchIds;
        return this;
    }

    /// <summary>
    /// Normaliza los filtros. Los días se toman en la zona <paramref name="zone"/> (la de la sucursal de la sesión): una fecha con
    /// «Z» u offset se lleva primero a esa zona; una sin zona ya es hora de pared de la sucursal.
    /// </summary>
    public static ReportFilters FromInput(ReportFiltersInput? input, DateTime utcNow, TimeZoneInfo zone)
    {
        DateTime now = DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(utcNow, zone), DateTimeKind.Unspecified);
        DateTime to = ParseDateTime(input?.To, zone) ?? now;
        DateTime from = ParseDateTime(input?.From, zone) ?? to.AddDays(-30);
        if (from > to) (from, to) = (to, from);
        return new ReportFilters
        {
            From = from.Date,
            To = to.Date.AddHours(23).AddMinutes(59).AddSeconds(59).AddMilliseconds(999),
            FromUtc = TimeZoneInfo.ConvertTimeToUtc(from.Date, zone),
            ToUtcExclusive = TimeZoneInfo.ConvertTimeToUtc(to.Date.AddDays(1), zone),
            TimeZoneId = zone.Id,
            Today = DateOnly.FromDateTime(now),
            BranchIds = ToIds(input?.BranchIds),
            EmployeeIds = ToIds(input?.EmployeeIds),
            CustomerIds = ToIds(input?.CustomerIds),
            AnimalIds = ToIds(input?.AnimalIds),
            ZoneIds = ToIds(input?.ZoneIds),
            Statuses = ToUpper(input?.Statuses),
            Species = ToUpper(input?.Species),
            Modules = input?.Modules is { Count: > 0 } m ? m.Distinct().OrderBy(x => x).ToArray() : Enum.GetValues<ReportModule>(),
            IncludeVoided = input?.IncludeVoided == true,
            Search = string.IsNullOrWhiteSpace(input?.Search) ? null : input!.Search!.Trim(),
        };
    }

    public ReportFilterState ToState() => new()
    {
        From = JavaLocalDateTime(From),
        To = JavaLocalDateTime(To),
        BranchIds = BranchIds.Select(i => i.ToString()).ToList(),
        EmployeeIds = EmployeeIds.Select(i => i.ToString()).ToList(),
        CustomerIds = CustomerIds.Select(i => i.ToString()).ToList(),
        AnimalIds = AnimalIds.Select(i => i.ToString()).ToList(),
        ZoneIds = ZoneIds.Select(i => i.ToString()).ToList(),
        Statuses = Statuses.ToList(),
        Species = Species.ToList(),
        Modules = Modules.ToList(),
        IncludeVoided = IncludeVoided,
        Search = Search,
    };

    private static Guid[] ToIds(List<string>? values) => values is null
        ? Array.Empty<Guid>()
        : values.Select(v => Guid.TryParse(v, out Guid id) ? (Guid?)id : null)
            .Where(v => Ids.Has(v)).Select(v => v!.Value).Distinct().ToArray();

    private static string[] ToUpper(List<string>? values) => values is null
        ? Array.Empty<string>()
        : values.Where(v => v is not null).Select(v => v.Trim()).Where(v => v.Length > 0)
            .Select(v => v.ToUpperInvariant().Replace(' ', '_')).Distinct().ToArray();

    /// <summary>Con zona se convierte a la hora de pared de <paramref name="zone"/>; sin zona ya lo es; por último, solo fecha.</summary>
    private static DateTime? ParseDateTime(string? value, TimeZoneInfo zone)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        string v = value.Trim();
        bool hasOffset = v.EndsWith('Z') || v.EndsWith('z') || System.Text.RegularExpressions.Regex.IsMatch(v, @"T.*[+-]\d{2}:?\d{2}$");
        if (hasOffset && DateTimeOffset.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dto))
            return DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeFromUtc(dto.UtcDateTime, zone), DateTimeKind.Unspecified);
        if (v.Contains('T') && DateTime.TryParse(v, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
            return DateTime.SpecifyKind(dt, DateTimeKind.Unspecified);
        if (DateOnly.TryParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            return d.ToDateTime(TimeOnly.MinValue);
        return null;
    }

    /// <summary>Formato de LocalDateTime.toString() de Java (omite segundos/fracción en cero).</summary>
    public static string JavaLocalDateTime(DateTime v)
    {
        string s = v.ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture);
        long ticks = v.Ticks % TimeSpan.TicksPerSecond;
        if (v.Second == 0 && ticks == 0) return s;
        s += v.ToString(":ss", CultureInfo.InvariantCulture);
        if (ticks == 0) return s;
        string frac = (ticks * 100).ToString("D9", CultureInfo.InvariantCulture);
        return s + "." + (frac.EndsWith("000000") ? frac[..3] : frac.EndsWith("000") ? frac[..6] : frac);
    }
}

/// <summary>Formatos numéricos es-PE (como ReportNumberUtils de Java).</summary>
public static class ReportFormat
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static string Currency(decimal value) =>
        (value < 0 ? "-" : "") + "S/ " + Math.Abs(Math.Round(value, 2, MidpointRounding.ToEven)).ToString("#,##0.00", Inv);

    public static string? Percentage(double? value) => value is null ? null : (value.Value * 100).ToString("#,##0.0", Inv) + " %";

    public static string F0(double v) => v.ToString("F0", Inv);
    public static string F1(double v) => v.ToString("F1", Inv);
    public static string F2(double v) => v.ToString("F2", Inv);
    public static string Int(int v) => v.ToString(Inv);
}

/// <summary>
/// Textos en español de los códigos que aparecen en los desgloses (estados, medios de pago, roles, especies…).
/// El <c>key</c> de cada ítem sigue siendo el código; solo cambia el <c>label</c> que se muestra. Coinciden con los del frontend.
/// </summary>
public static class ReportLabels
{
    private static Func<string?, string> Map(params (string Code, string Label)[] pairs)
    {
        var dict = pairs.ToDictionary(p => p.Code, p => p.Label, StringComparer.OrdinalIgnoreCase);
        return code => code is not null && dict.TryGetValue(code, out string? label) ? label : code ?? "";
    }

    public static readonly Func<string?, string> ClinicalAttention = Map(("OPEN", "Abierta"), ("IN_PROGRESS", "En progreso"),
        ("WAITING_LAB", "Esperando a laboratorio"), ("READY_TO_BILL", "Listo para facturar"), ("CLOSED", "Cerrada"), ("CANCELED", "Cancelada"));

    public static readonly Func<string?, string> LabRequest = Map(("REQUESTED", "Solicitado"), ("IN_PROGRESS", "En progreso"),
        ("COMPLETED", "Completado"), ("CANCELED", "Cancelado"));

    public static readonly Func<string?, string> SurgicalReport = Map(("DRAFT", "Borrador"), ("IN_PROGRESS", "En progreso"),
        ("READY_TO_BILL", "Listo para facturar"), ("COMPLETED", "Completado"), ("CANCELLED", "Cancelado"));

    public static readonly Func<string?, string> FieldVisit = Map(("PLANNED", "Planificada"), ("IN_PROGRESS", "En progreso"),
        ("COMPLETED", "Completada"), ("CANCELED", "Cancelada"));

    public static readonly Func<string?, string> Appointment = Map(("REQUESTED", "Solicitada"), ("SCHEDULED", "Programada"),
        ("CONFIRMED", "Confirmada"), ("CHECKED_IN", "Registrada"), ("IN_PROGRESS", "En curso"), ("COMPLETED", "Completada"),
        ("CANCELED", "Cancelada"), ("NO_SHOW", "No asistió"), ("ASSIGNED", "Asignada"));

    public static readonly Func<string?, string> PaymentMethod = Map(("CASH", "Efectivo"), ("CREDIT_CARD", "Tarjeta de crédito"),
        ("DEBIT_CARD", "Tarjeta de débito"), ("YAPE", "Yape"), ("PLIN", "Plin"), ("BANK_TRANSFER", "Transferencia bancaria"),
        ("MOBILE_PAYMENT", "Pago móvil"), ("CHECK", "Cheque"), ("OTHER", "Otros"));

    public static readonly Func<string?, string> CashMovement = Map(("INCOME", "Ingresos"), ("EXPENSE", "Egresos"));

    public static readonly Func<string?, string> Payable = Map(("PENDING", "Pendiente"), ("PARTIALLY_PAID", "Pago parcial"), ("PAID", "Pagada"));

    public static readonly Func<string?, string> Role = Map(("ROLE_USER", "Cliente"), ("ROLE_ADMIN", "Administrador"),
        ("ROLE_VETERINARIAN", "Veterinario"), ("ROLE_ASSISTANT", "Asistente"), ("ROLE_RECEPTIONIST", "Recepcionista"),
        ("ROLE_MANAGER", "Gerente"), ("ROLE_GROOMER", "Peluquero"), ("ROLE_SUPERVISOR", "Supervisor"),
        ("ROLE_WAREHOUSE", "Encargado de almacén"), ("ROLE_CASHIER", "Cajero"));
}
