using VetSaas.Modules.Billing.Domain;
using VetSaas.Shared.Application;

namespace VetSaas.Modules.Billing.Application;

/// <summary>Claves de los módulos de funcionalidad (= Addon.Code). Las usan FeatureGateMap y el frontend.</summary>
public static class FeatureKeys
{
    public const string Fieldwork = "fieldwork";
    public const string Grooming = "grooming";
    public const string Hospitalization = "hospitalization";
    public const string Laboratory = "laboratory";
    public const string AdvancedReports = "advanced_reports";
    public const string OnlineBooking = "online_booking";

    public static readonly string[] All =
    [
        Fieldwork,
        Grooming,
        Hospitalization,
        Laboratory,
        AdvancedReports,
        OnlineBooking,
    ];
}

/// <summary>Recursos de capacidad del plan base que se amplían con módulos de categoría «capacity».</summary>
public static class CapacityResources
{
    public const string Users = "users";
    public const string Branches = "branches";

    public static readonly string[] All = [Users, Branches];

    public static int Included(Plan plan, string resource) => resource switch
    {
        Users => plan.MaxUsers,
        Branches => plan.MaxBranches,
        _ => 0,
    };
}

/// <summary>Métricas mensuales con cupo (para módulos con modelo Levels y QuotaMetric).</summary>
public static class UsageMetrics
{
    public static readonly string[] All = [];
}

public sealed record AddonSelectionDto(string Code, int Quantity);

public sealed record QuoteLineDto(string Code, string Name, string Category, int Quantity, string UnitLabel, decimal Monthly);

public sealed record QuoteDto(
    string PlanCode,
    string PlanName,
    string Currency,
    string Cycle,
    List<QuoteLineDto> Lines,
    decimal Subtotal,
    decimal BundleDiscount,
    decimal Monthly,
    int PeriodMonths,
    decimal PeriodTotal);

/// <summary>
/// Cálculo único de precios modulares (plan base + módulos extra, descuento por paquete, ciclo anual y prorrateo).
/// Normaliza la selección: Flat → 1, PerUnit → múltiplo del bloque, Levels → nivel existente, tope MaxQuantity.
/// </summary>
public static class PricingCalculator
{
    public static (QuoteDto Quote, List<AddonSelectionDto> Normalized) Quote(
        Plan plan,
        IReadOnlyCollection<Addon> catalog,
        IEnumerable<AddonSelectionDto>? selection,
        BillingCycle cycle,
        IReadOnlySet<string>? keepInactive = null)
    {
        List<AddonSelectionDto> normalized = Normalize(catalog, selection, keepInactive);
        List<QuoteLineDto> lines = [new(plan.Code, $"Plan {plan.Name}", "base", 1, "", plan.MonthlyPrice)];
        decimal bundleBase = 0;
        int bundleCount = 0;

        foreach (AddonSelectionDto item in normalized)
        {
            Addon addon = catalog.First(a => a.Code == item.Code);
            decimal monthly = Round(MonthlyFor(plan, addon, item.Quantity));
            lines.Add(new QuoteLineDto(addon.Code, addon.Name, addon.Category, item.Quantity, addon.UnitLabel, monthly));
            if (addon.CountsForBundle)
            {
                bundleBase += monthly;
                bundleCount++;
            }
        }

        decimal subtotal = lines.Sum(l => l.Monthly);
        decimal discount = bundleCount >= plan.BundleMinAddons && plan.BundleMinAddons > 0
            ? Round(bundleBase * plan.BundleDiscountPercent / 100m)
            : 0m;
        decimal monthlyTotal = subtotal - discount;
        int months = cycle == BillingCycle.Yearly ? Math.Max(1, plan.YearlyMonths) : 1;

        var quote = new QuoteDto(
            plan.Code,
            plan.Name,
            plan.Currency,
            cycle.ToString(),
            lines,
            subtotal,
            discount,
            monthlyTotal,
            months,
            Round(monthlyTotal * months));

        return (quote, normalized);
    }

    public static decimal MonthlyFor(Plan plan, Addon addon, int quantity)
    {
        if (quantity <= 0) return 0;

        switch (addon.PricingModel)
        {
            case AddonPricingModel.Flat:
                return addon.UnitPrice;

            case AddonPricingModel.PerUnit:
                return (int)Math.Ceiling(quantity / (double)Math.Max(1, addon.UnitSize)) * addon.UnitPrice;

            case AddonPricingModel.Levels:
                return addon.Tiers.FirstOrDefault(t => t.UpTo == quantity)?.Price ?? 0;

            case AddonPricingModel.Graduated:
            {
                // Las unidades extra continúan después de las incluidas en el plan base.
                int included = addon.Resource is null ? 0 : Math.Max(0, CapacityResources.Included(plan, addon.Resource));
                int from = included + 1;
                int to = included + quantity;
                decimal total = 0;
                int previousTop = 0;
                foreach (AddonTier tier in addon.Tiers.OrderBy(t => t.UpTo ?? int.MaxValue))
                {
                    int top = tier.UpTo ?? int.MaxValue;
                    int lo = Math.Max(from, previousTop + 1);
                    int hi = Math.Min(to, top);
                    if (hi >= lo) total += (hi - lo + 1) * tier.Price;
                    previousTop = top;
                    if (top >= to) break;
                }
                return total;
            }

            default:
                return 0;
        }
    }

    /// <summary>
    /// Calcula el cobro prorrateado por días restantes del período vigente al subir o agregar módulos.
    /// Si el nuevo total no supera al actual, devuelve 0 (las bajas nunca generan cobro ni crédito inmediato).
    /// </summary>
    public static decimal Prorate(
        decimal currentPeriodTotal,
        decimal newPeriodTotal,
        DateTime periodStart,
        DateTime periodEnd,
        DateTime now)
    {
        decimal delta = newPeriodTotal - currentPeriodTotal;
        if (delta <= 0) return 0;
        double totalDays = (periodEnd - periodStart).TotalDays;
        if (totalDays <= 0) return 0;
        double fraction = Math.Clamp((periodEnd - now).TotalDays / totalDays, 0, 1);
        return Math.Max(0, Round(delta * (decimal)fraction));
    }

    /// <param name="keepInactive">Módulos que la empresa ya tiene: puede conservarlos aunque se hayan retirado del catálogo.</param>
    private static List<AddonSelectionDto> Normalize(
        IReadOnlyCollection<Addon> catalog,
        IEnumerable<AddonSelectionDto>? selection,
        IReadOnlySet<string>? keepInactive)
    {
        Dictionary<string, int> merged = [];
        foreach (AddonSelectionDto item in selection ?? [])
        {
            string code = (item.Code ?? "").Trim().ToLowerInvariant();
            if (code.Length == 0 || item.Quantity <= 0) continue;
            merged[code] = item.Quantity;
        }

        List<AddonSelectionDto> result = [];
        foreach ((string code, int requested) in merged)
        {
            Addon addon = catalog.FirstOrDefault(x => x.Code == code && (x.IsActive || keepInactive?.Contains(code) == true))
                ?? throw new BadRequestException($"El módulo «{code}» no existe o ya no está disponible.");

            int qty = addon.PricingModel switch
            {
                AddonPricingModel.Flat => 1,
                AddonPricingModel.PerUnit => (int)Math.Ceiling(requested / (double)Math.Max(1, addon.UnitSize)) * Math.Max(1, addon.UnitSize),
                AddonPricingModel.Levels => addon.Tiers.Any(t => t.UpTo == requested)
                    ? requested
                    : throw new BadRequestException($"Elige uno de los niveles disponibles de «{addon.Name}»."),
                _ => requested,
            };

            if (addon.MaxQuantity is int max && qty > max)
                throw new BadRequestException($"«{addon.Name}» admite como máximo {max} {addon.UnitLabel}.");

            result.Add(new AddonSelectionDto(addon.Code, qty));
        }

        return [.. result.OrderBy(r => catalog.First(a => a.Code == r.Code).SortOrder)];
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
