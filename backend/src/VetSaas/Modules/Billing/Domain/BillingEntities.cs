using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetSaas.Modules.Billing.Domain;

/// <summary>Forma de cobro de un módulo extra.</summary>
public enum AddonPricingModel
{
    /// <summary>Precio mensual fijo.</summary>
    Flat,
    /// <summary>Precio por bloque de <see cref="Addon.UnitSize"/> unidades.</summary>
    PerUnit,
    /// <summary>Precio por tramos según cantidad acumulada (incluyendo lo incluido en el plan base).</summary>
    Graduated,
    /// <summary>Niveles discretos de cupo mensual (cada nivel define cupo y precio).</summary>
    Levels,
}

/// <summary>Ciclo de facturación de una suscripción.</summary>
public enum BillingCycle
{
    Monthly,
    Yearly,
}

/// <summary>Estado de una suscripción. A lo sumo una ACTIVE por empresa.</summary>
public enum SubscriptionStatus
{
    ACTIVE,
    ENDED,
}

/// <summary>Estado de un pago de suscripción.</summary>
public enum PaymentStatus
{
    PENDING,
    PAID,
    FAILED,
    REFUNDED,
}

public static class AddonCategories
{
    public const string Capacity = "capacity";
    public const string Feature = "feature";
}

/// <summary>
/// Plan base («Clínica»): incluye cantidades base de usuarios y sucursales (-1 = ilimitado) y las reglas comerciales
/// comunes (meses cobrados al pagar anual y descuento por paquete de módulos).
/// </summary>
[Table("plans")]
public class Plan
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public decimal MonthlyPrice { get; set; }

    [MaxLength(3)]
    public string Currency { get; set; } = "PEN";

    /// <summary>Usuarios activos incluidos en el plan base (-1 = ilimitado).</summary>
    public int MaxUsers { get; set; } = 3;

    /// <summary>Sucursales incluidas en el plan base (-1 = ilimitado).</summary>
    public int MaxBranches { get; set; } = 1;

    /// <summary>Meses cobrados al pagar ciclo anual (p. ej. 10 = dos meses gratis).</summary>
    public int YearlyMonths { get; set; } = 10;

    /// <summary>Desde esta cantidad de módulos de funcionalidad se aplica <see cref="BundleDiscountPercent"/>.</summary>
    public int BundleMinAddons { get; set; } = 3;

    public decimal BundleDiscountPercent { get; set; } = 10;

    /// <summary>Funcionalidades incluidas en el plan base (informativo para catálogo y web).</summary>
    public string[] Features { get; set; } = [];

    [MaxLength(40)]
    public string SupportLevel { get; set; } = "email";

    public bool Highlighted { get; set; }

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}

/// <summary>Tramo o nivel de precio de un módulo extra.</summary>
public class AddonTier
{
    /// <summary>Tope del tramo (Graduated, null = sin tope) o cupo del nivel (Levels).</summary>
    public int? UpTo { get; set; }

    public decimal Price { get; set; }
}

/// <summary>
/// Módulo extra del catálogo (capacidad o funcionalidad). Editable desde el panel de plataforma;
/// los cambios aplican a contrataciones y renovaciones nuevas.
/// </summary>
[Table("addons")]
public class Addon
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [MaxLength(50)]
    public string Code { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    /// <summary>capacity | feature.</summary>
    [MaxLength(20)]
    public string Category { get; set; } = AddonCategories.Feature;

    public AddonPricingModel PricingModel { get; set; } = AddonPricingModel.Flat;

    public decimal UnitPrice { get; set; }

    public int UnitSize { get; set; } = 1;

    [MaxLength(50)]
    public string UnitLabel { get; set; } = string.Empty;

    public List<AddonTier> Tiers { get; set; } = [];

    /// <summary>Solo capacity: recurso que amplía (users | branches).</summary>
    [MaxLength(30)]
    public string? Resource { get; set; }

    /// <summary>Solo Levels: métrica mensual cuyo cupo define este módulo.</summary>
    [MaxLength(50)]
    public string? QuotaMetric { get; set; }

    public int? MaxQuantity { get; set; }

    /// <summary>Si suma para el descuento por paquete (módulos de funcionalidad).</summary>
    public bool CountsForBundle { get; set; }

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}

/// <summary>
/// Módulo extra contratado por una clínica.
/// Las reducciones o bajas no aplican de inmediato: quedan en <see cref="PendingQuantity"/> hasta el fin del período.
/// </summary>
[Table("tenant_addons")]
public class TenantAddon
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TenantId { get; set; }

    [MaxLength(50)]
    public string AddonCode { get; set; } = string.Empty;

    public int Quantity { get; set; }

    /// <summary>Cantidad que regirá al terminar el período pagado (0 = se quita). Null = sin cambio programado.</summary>
    public int? PendingQuantity { get; set; }

    /// <summary>checkout | change | admin | legacy_plan.</summary>
    [MaxLength(30)]
    public string Source { get; set; } = "checkout";

    public DateTime StartedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}

/// <summary>Consumo mensual por empresa y métrica con cupo. <see cref="Period"/> en formato UTC «AAAA-MM».</summary>
[Table("usage_counters")]
public class UsageCounter
{
    public Guid TenantId { get; set; }

    [MaxLength(50)]
    public string Metric { get; set; } = string.Empty;

    /// <summary>Mes UTC en formato «AAAA-MM».</summary>
    [MaxLength(7)]
    public string Period { get; set; } = string.Empty;

    public int Count { get; set; }

    public DateTime UpdatedAt { get; set; }
}

/// <summary>Línea congelada de una suscripción (plan base o módulo extra).</summary>
public class SubscriptionItem
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Monthly { get; set; }
}

/// <summary>Historial de suscripciones de una empresa. A lo sumo una ACTIVE por empresa (índice único parcial).</summary>
[Table("subscriptions")]
public class Subscription
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TenantId { get; set; }

    [MaxLength(50)]
    public string PlanCode { get; set; } = string.Empty;

    public BillingCycle Cycle { get; set; } = BillingCycle.Monthly;

    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.ACTIVE;

    /// <summary>Precio del período congelado al contratar o actualizar.</summary>
    public decimal Price { get; set; }

    [MaxLength(3)]
    public string Currency { get; set; } = "PEN";

    /// <summary>Detalle congelado de plan base y módulos contratados (jsonb).</summary>
    public List<SubscriptionItem> Items { get; set; } = [];

    public DateTime StartedAt { get; set; }

    public DateTime CurrentPeriodEnd { get; set; }

    /// <summary>Si es true, sigue activa hasta <see cref="CurrentPeriodEnd"/> y pasa a CANCELLED al terminar.</summary>
    public bool CancelAtPeriodEnd { get; set; }

    public DateTime? EndedAt { get; set; }

    /// <summary>checkout | admin_manual | trial_conversion.</summary>
    [MaxLength(30)]
    public string Source { get; set; } = "checkout";

    [MaxLength(50)]
    public string? EndReason { get; set; }

    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Pago de suscripción (simulado o manual). Nunca se almacena el número completo de tarjeta, solo los últimos 4 dígitos.
/// </summary>
[Table("subscription_payments")]
public class SubscriptionPayment
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid TenantId { get; set; }

    public Guid? SubscriptionId { get; set; }

    /// <summary>subscription | addons | manual.</summary>
    [MaxLength(30)]
    public string Kind { get; set; } = "subscription";

    [MaxLength(50)]
    public string PlanCode { get; set; } = string.Empty;

    public BillingCycle? Cycle { get; set; }

    public decimal Amount { get; set; }

    [MaxLength(3)]
    public string Currency { get; set; } = "PEN";

    public PaymentStatus Status { get; set; } = PaymentStatus.PENDING;

    /// <summary>simulated_card | manual.</summary>
    [MaxLength(30)]
    public string Method { get; set; } = "simulated_card";

    [MaxLength(4)]
    public string? CardLast4 { get; set; }

    [MaxLength(64)]
    public string Reference { get; set; } = string.Empty;

    /// <summary>Correlativo GAE-VET-AAAA-NNNNNN asignado a pagos aprobados.</summary>
    [MaxLength(30)]
    public string? InvoiceNumber { get; set; }

    [MaxLength(300)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? FailureReason { get; set; }

    /// <summary>Identificador del usuario de clínica o superadmin que originó el cobro.</summary>
    [MaxLength(64)]
    public string? CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? PaidAt { get; set; }

    public DateTime? RefundedAt { get; set; }
}
