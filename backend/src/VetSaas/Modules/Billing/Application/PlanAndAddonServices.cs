using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using VetSaas.Modules.Billing.Domain;
using VetSaas.Modules.Platform.Application;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Persistence;

namespace VetSaas.Modules.Billing.Application;

public interface IPlanService
{
    Task<List<PlanDto>> ListPublicAsync(CancellationToken ct = default);
    Task<List<AdminPlanDto>> ListAllAsync(CancellationToken ct = default);
    Task<AdminPlanDto> CreateAsync(SavePlanDto dto, CancellationToken ct = default);
    Task<AdminPlanDto> UpdateAsync(Guid id, SavePlanDto dto, CancellationToken ct = default);
    Task<Plan?> FindByCodeAsync(string code, CancellationToken ct = default);
    Task<Plan?> FindDefaultAsync(CancellationToken ct = default);
}

public interface IAddonService
{
    Task<List<AddonDto>> ListPublicAsync(CancellationToken ct = default);
    Task<List<AdminAddonDto>> ListAllAsync(CancellationToken ct = default);
    Task<AdminAddonDto> CreateAsync(SaveAddonDto dto, CancellationToken ct = default);
    Task<AdminAddonDto> UpdateAsync(Guid id, SaveAddonDto dto, CancellationToken ct = default);
    Task<QuoteDto> QuoteAsync(QuoteRequestDto dto, CancellationToken ct = default);
}

public sealed partial class PlanService : IPlanService
{
    [GeneratedRegex("^[a-z][a-z0-9_-]{1,49}$")]
    private static partial Regex CodeRegex();

    private readonly PlatformDbContext _db;
    private readonly IPlatformAuditService _audit;
    private readonly IEntitlementService _entitlements;

    public PlanService(PlatformDbContext db, IPlatformAuditService audit, IEntitlementService entitlements)
    {
        _db = db;
        _audit = audit;
        _entitlements = entitlements;
    }

    public async Task<List<PlanDto>> ListPublicAsync(CancellationToken ct = default) =>
        (await _db.Plans.AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.MonthlyPrice)
            .ToListAsync(ct))
        .Select(ToPublic)
        .ToList();

    public async Task<List<AdminPlanDto>> ListAllAsync(CancellationToken ct = default)
    {
        List<Plan> plans = await _db.Plans.AsNoTracking()
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.MonthlyPrice)
            .ToListAsync(ct);

        Dictionary<string, int> usage = await _db.Tenants.AsNoTracking()
            .GroupBy(t => t.PlanCode)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);

        return plans.Select(p => ToAdmin(p, usage.GetValueOrDefault(p.Code))).ToList();
    }

    public Task<Plan?> FindByCodeAsync(string code, CancellationToken ct = default) =>
        _db.Plans.AsNoTracking().FirstOrDefaultAsync(p => p.Code == code.Trim().ToLowerInvariant(), ct);

    public Task<Plan?> FindDefaultAsync(CancellationToken ct = default) =>
        _db.Plans.AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.MonthlyPrice)
            .FirstOrDefaultAsync(ct);

    public async Task<AdminPlanDto> CreateAsync(SavePlanDto dto, CancellationToken ct = default)
    {
        Validate(dto);
        string code = dto.Code.Trim().ToLowerInvariant();
        if (await _db.Plans.AnyAsync(p => p.Code == code, ct))
            throw new BusinessRuleException($"Ya existe un plan con el código «{code}».");

        DateTime now = PlatformTime.UtcNow();
        var plan = new Plan { Code = code, CreatedAt = now, UpdatedAt = now };
        Apply(plan, dto);
        _db.Plans.Add(plan);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync("plan.create", "plan", plan.Id.ToString(), null,
            $"Plan «{plan.Name}» ({code}) creado",
            new { plan.Code, plan.MonthlyPrice, plan.MaxUsers, plan.MaxBranches, plan.YearlyMonths }, ct);

        return ToAdmin(plan, 0);
    }

    public async Task<AdminPlanDto> UpdateAsync(Guid id, SavePlanDto dto, CancellationToken ct = default)
    {
        Validate(dto);
        Plan plan = await _db.Plans.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException("Plan no encontrado");

        if (!string.Equals(plan.Code, dto.Code.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new BusinessRuleException("El código de un plan no se puede cambiar.");

        if (plan.IsActive && !dto.IsActive && !await _db.Plans.AnyAsync(p => p.Id != id && p.IsActive, ct))
            throw new BusinessRuleException("Debe quedar al menos un plan activo.");

        var before = new
        {
            plan.MonthlyPrice,
            plan.MaxUsers,
            plan.MaxBranches,
            plan.YearlyMonths,
            plan.BundleMinAddons,
            plan.BundleDiscountPercent,
            plan.IsActive,
        };

        Apply(plan, dto);
        plan.UpdatedAt = PlatformTime.UtcNow();
        await _db.SaveChangesAsync(ct);

        List<Guid> affectedTenants = await _db.Tenants.AsNoTracking()
            .Where(t => t.PlanCode == plan.Code)
            .Select(t => t.Id)
            .ToListAsync(ct);
        foreach (Guid tenantId in affectedTenants)
            _entitlements.Invalidate(tenantId);

        await _audit.LogAsync("plan.update", "plan", plan.Id.ToString(), null,
            $"Plan «{plan.Name}» actualizado",
            new
            {
                before,
                after = new
                {
                    plan.MonthlyPrice,
                    plan.MaxUsers,
                    plan.MaxBranches,
                    plan.YearlyMonths,
                    plan.BundleMinAddons,
                    plan.BundleDiscountPercent,
                    plan.IsActive,
                },
            }, ct);

        return ToAdmin(plan, affectedTenants.Count);
    }

    private static void Apply(Plan plan, SavePlanDto dto)
    {
        plan.Name = dto.Name.Trim();
        plan.MonthlyPrice = dto.MonthlyPrice;
        plan.Currency = dto.Currency.Trim().ToUpperInvariant();
        plan.MaxUsers = dto.MaxUsers;
        plan.MaxBranches = dto.MaxBranches;
        plan.YearlyMonths = dto.YearlyMonths;
        plan.BundleMinAddons = dto.BundleMinAddons;
        plan.BundleDiscountPercent = dto.BundleDiscountPercent;
        plan.Features = (dto.Features ?? [])
            .Select(f => f.Trim())
            .Where(f => f.Length > 0)
            .Distinct()
            .ToArray();
        plan.SupportLevel = dto.SupportLevel.Trim();
        plan.Highlighted = dto.Highlighted;
        plan.IsActive = dto.IsActive;
        plan.SortOrder = dto.SortOrder;
    }

    private static void Validate(SavePlanDto dto)
    {
        if (!CodeRegex().IsMatch(dto.Code?.Trim().ToLowerInvariant() ?? ""))
            throw new BadRequestException("El código debe tener 2–50 caracteres: minúsculas, números y guiones.");
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new BadRequestException("El nombre del plan es obligatorio.");
        if (dto.MonthlyPrice < 0)
            throw new BadRequestException("El precio mensual no puede ser negativo.");
        if (dto.YearlyMonths is < 1 or > 12)
            throw new BadRequestException("Los meses cobrados al pagar anual deben estar entre 1 y 12.");
        if (dto.BundleMinAddons < 0)
            throw new BadRequestException("La cantidad mínima de módulos para descuento no puede ser negativa.");
        if (dto.BundleDiscountPercent is < 0 or > 100)
            throw new BadRequestException("El descuento por paquete debe estar entre 0 y 100 %.");
        if (dto.Currency?.Trim().Length != 3)
            throw new BadRequestException("La moneda debe ser un código de 3 letras (p. ej. PEN).");
        foreach (int limit in new[] { dto.MaxUsers, dto.MaxBranches })
        {
            if (limit != -1 && limit < 1)
                throw new BadRequestException("Los límites deben ser -1 (ilimitado) o mayores a 0.");
        }
        if (string.IsNullOrWhiteSpace(dto.SupportLevel))
            throw new BadRequestException("El nivel de soporte es obligatorio.");
    }

    private static PlanDto ToPublic(Plan p) => new(
        p.Code, p.Name, p.MonthlyPrice, p.Currency, p.MaxUsers, p.MaxBranches,
        p.YearlyMonths, p.BundleMinAddons, p.BundleDiscountPercent,
        p.Features, p.SupportLevel, p.Highlighted, p.IsActive);

    private static AdminPlanDto ToAdmin(Plan p, int tenantsCount) => new(
        p.Id, p.Code, p.Name, p.MonthlyPrice, p.Currency, p.MaxUsers, p.MaxBranches,
        p.YearlyMonths, p.BundleMinAddons, p.BundleDiscountPercent,
        p.Features, p.SupportLevel, p.Highlighted, p.IsActive, p.SortOrder, tenantsCount);
}

public sealed partial class AddonService : IAddonService
{
    [GeneratedRegex("^[a-z][a-z0-9_]{1,49}$")]
    private static partial Regex CodeRegex();

    private readonly PlatformDbContext _db;
    private readonly IPlatformAuditService _audit;
    private readonly IEntitlementService _entitlements;

    public AddonService(PlatformDbContext db, IPlatformAuditService audit, IEntitlementService entitlements)
    {
        _db = db;
        _audit = audit;
        _entitlements = entitlements;
    }

    public async Task<List<AddonDto>> ListPublicAsync(CancellationToken ct = default) =>
        (await _db.Addons.AsNoTracking()
            .Where(a => a.IsActive)
            .OrderBy(a => a.SortOrder)
            .ToListAsync(ct))
        .Select(ToPublic)
        .ToList();

    public async Task<List<AdminAddonDto>> ListAllAsync(CancellationToken ct = default)
    {
        List<Addon> addons = await _db.Addons.AsNoTracking()
            .OrderBy(a => a.SortOrder)
            .ToListAsync(ct);

        Dictionary<string, int> usage = await _db.TenantAddons.AsNoTracking()
            .Where(a => a.Quantity > 0)
            .GroupBy(a => a.AddonCode)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);

        return addons.Select(a => ToAdmin(a, usage.GetValueOrDefault(a.Code))).ToList();
    }

    public async Task<AdminAddonDto> CreateAsync(SaveAddonDto dto, CancellationToken ct = default)
    {
        AddonPricingModel model = Validate(dto);
        string code = dto.Code.Trim().ToLowerInvariant();
        if (await _db.Addons.AnyAsync(a => a.Code == code, ct))
            throw new BusinessRuleException($"Ya existe un módulo con el código «{code}».");

        DateTime now = PlatformTime.UtcNow();
        var addon = new Addon { Code = code, CreatedAt = now, UpdatedAt = now };
        Apply(addon, dto, model);
        _db.Addons.Add(addon);
        await _db.SaveChangesAsync(ct);

        await _audit.LogAsync("addon.create", "addon", addon.Id.ToString(), null,
            $"Módulo «{addon.Name}» ({code}) creado",
            new { addon.Code, addon.Category, pricingModel = addon.PricingModel.ToString(), addon.UnitPrice }, ct);

        return ToAdmin(addon, 0);
    }

    public async Task<AdminAddonDto> UpdateAsync(Guid id, SaveAddonDto dto, CancellationToken ct = default)
    {
        AddonPricingModel model = Validate(dto);
        Addon addon = await _db.Addons.FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundException("Módulo no encontrado");

        if (!string.Equals(addon.Code, dto.Code.Trim(), StringComparison.OrdinalIgnoreCase))
            throw new BusinessRuleException("El código de un módulo no se puede cambiar.");

        if (addon.Category != dto.Category.Trim().ToLowerInvariant() || addon.PricingModel != model)
        {
            if (await _db.TenantAddons.AnyAsync(t => t.AddonCode == addon.Code && t.Quantity > 0, ct))
                throw new BusinessRuleException("Hay clínicas con este módulo: no se puede cambiar su categoría ni su forma de cobro.");
        }

        var before = new { addon.UnitPrice, addon.UnitSize, addon.Tiers, addon.IsActive };
        Apply(addon, dto, model);
        addon.UpdatedAt = PlatformTime.UtcNow();
        await _db.SaveChangesAsync(ct);

        List<Guid> affectedTenants = await _db.TenantAddons.AsNoTracking()
            .Where(t => t.AddonCode == addon.Code && t.Quantity > 0)
            .Select(t => t.TenantId)
            .Distinct()
            .ToListAsync(ct);
        foreach (Guid tenantId in affectedTenants)
            _entitlements.Invalidate(tenantId);

        await _audit.LogAsync("addon.update", "addon", addon.Id.ToString(), null,
            $"Módulo «{addon.Name}» actualizado",
            new { before, after = new { addon.UnitPrice, addon.UnitSize, addon.Tiers, addon.IsActive } }, ct);

        return ToAdmin(addon, affectedTenants.Count);
    }

    public async Task<QuoteDto> QuoteAsync(QuoteRequestDto dto, CancellationToken ct = default)
    {
        Plan plan = await FindPlanAsync(_db, dto.PlanCode, ct: ct);
        List<Addon> catalog = await _db.Addons.AsNoTracking().ToListAsync(ct);
        BillingCycle cycle = string.IsNullOrWhiteSpace(dto.Cycle)
            ? BillingCycle.Monthly
            : Enum.TryParse(dto.Cycle.Trim(), true, out BillingCycle parsed)
                ? parsed
                : throw new BadRequestException("Ciclo de facturación inválido (Monthly | Yearly).");
        return PricingCalculator.Quote(plan, catalog, dto.Addons, cycle).Quote;
    }

    /// <summary>Devuelve el plan solicitado o el plan base activo de menor orden.</summary>
    public static async Task<Plan> FindPlanAsync(PlatformDbContext db, string? code, bool allowInactive = false,
        CancellationToken ct = default)
    {
        IQueryable<Plan> query = db.Plans.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(code))
        {
            string normalized = code.Trim().ToLowerInvariant();
            return await query.FirstOrDefaultAsync(p => p.Code == normalized && (p.IsActive || allowInactive), ct)
                ?? throw new BadRequestException("Selecciona un plan válido.");
        }
        return await query
            .Where(p => p.IsActive)
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.MonthlyPrice)
            .FirstOrDefaultAsync(ct)
            ?? throw new BusinessRuleException("No hay un plan base activo.");
    }

    private static void Apply(Addon addon, SaveAddonDto dto, AddonPricingModel model)
    {
        addon.Name = dto.Name.Trim();
        addon.Description = dto.Description?.Trim() ?? "";
        addon.Category = dto.Category.Trim().ToLowerInvariant();
        addon.PricingModel = model;
        addon.UnitPrice = dto.UnitPrice;
        addon.UnitSize = Math.Max(1, dto.UnitSize);
        addon.UnitLabel = (dto.UnitLabel ?? "").Trim();
        addon.Tiers = (dto.Tiers ?? [])
            .OrderBy(t => t.UpTo ?? int.MaxValue)
            .Select(t => new AddonTier { UpTo = t.UpTo, Price = t.Price })
            .ToList();
        addon.Resource = addon.Category == AddonCategories.Capacity ? dto.Resource?.Trim().ToLowerInvariant() : null;
        addon.QuotaMetric = model == AddonPricingModel.Levels ? dto.QuotaMetric?.Trim().ToLowerInvariant() : null;
        addon.MaxQuantity = dto.MaxQuantity;
        addon.CountsForBundle = addon.Category == AddonCategories.Feature && dto.CountsForBundle;
        addon.IsActive = dto.IsActive;
        addon.SortOrder = dto.SortOrder;
    }

    private static AddonPricingModel Validate(SaveAddonDto dto)
    {
        if (!CodeRegex().IsMatch(dto.Code?.Trim().ToLowerInvariant() ?? ""))
            throw new BadRequestException("El código debe tener 2–50 caracteres: minúsculas, números y guion bajo.");
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new BadRequestException("El nombre del módulo es obligatorio.");
        if ((dto.Description?.Length ?? 0) > 500)
            throw new BadRequestException("La descripción admite hasta 500 caracteres.");
        if (!Enum.TryParse(dto.PricingModel?.Trim(), true, out AddonPricingModel model))
            throw new BadRequestException("Forma de cobro inválida (Flat | PerUnit | Graduated | Levels).");
        if (dto.UnitPrice < 0)
            throw new BadRequestException("El precio no puede ser negativo.");
        if (dto.MaxQuantity is < 1)
            throw new BadRequestException("La cantidad máxima debe ser mayor a 0.");

        List<AddonTierDto> tiers = dto.Tiers ?? [];
        if (tiers.Any(t => t.Price < 0))
            throw new BadRequestException("Los precios de los tramos no pueden ser negativos.");

        string category = dto.Category?.Trim().ToLowerInvariant() ?? "";
        if (category == AddonCategories.Capacity)
        {
            if (string.IsNullOrWhiteSpace(dto.UnitLabel))
                throw new BadRequestException("Indica la etiqueta de unidad (p. ej. «usuarios»).");
            if (!CapacityResources.All.Contains(dto.Resource?.Trim().ToLowerInvariant()))
                throw new BadRequestException("Un módulo de capacidad debe indicar qué límite amplía (users | branches).");
            if (model is not (AddonPricingModel.PerUnit or AddonPricingModel.Graduated))
                throw new BadRequestException("Un módulo de capacidad se cobra por cantidad (PerUnit o Graduated).");
        }
        else if (category != AddonCategories.Feature)
        {
            throw new BadRequestException("La categoría debe ser capacity o feature.");
        }

        switch (model)
        {
            case AddonPricingModel.Levels:
                if (tiers.Count == 0 || tiers.Any(t => t.UpTo is null or < 1)
                    || tiers.Select(t => t.UpTo).Distinct().Count() != tiers.Count)
                    throw new BadRequestException("Los niveles necesitan un cupo distinto y mayor a 0 cada uno.");
                if (string.IsNullOrWhiteSpace(dto.QuotaMetric))
                    throw new BadRequestException("Un módulo por niveles debe indicar la métrica de cupo (quotaMetric).");
                break;

            case AddonPricingModel.Graduated:
                if (tiers.Count == 0 || tiers.Count(t => t.UpTo is null) > 1 || tiers.Any(t => t.UpTo is < 1)
                    || tiers.Where(t => t.UpTo is not null).Select(t => t.UpTo).Distinct().Count() != tiers.Count(t => t.UpTo is not null))
                    throw new BadRequestException("Los tramos necesitan topes distintos (solo el último puede ser sin tope).");
                break;

            case AddonPricingModel.PerUnit:
                if (dto.UnitSize < 1)
                    throw new BadRequestException("El tamaño del bloque debe ser al menos 1.");
                break;
        }

        return model;
    }

    private static List<AddonTierDto> MapTiers(Addon addon) =>
        addon.Tiers.Select(t => new AddonTierDto(t.UpTo, t.Price)).ToList();

    private static AddonDto ToPublic(Addon a) => new(
        a.Code, a.Name, a.Description, a.Category, a.PricingModel.ToString(), a.UnitPrice,
        a.UnitSize, a.UnitLabel, MapTiers(a), a.Resource, a.QuotaMetric, a.MaxQuantity,
        a.CountsForBundle, a.SortOrder);

    private static AdminAddonDto ToAdmin(Addon a, int tenantsCount) => new(
        a.Id, a.Code, a.Name, a.Description, a.Category, a.PricingModel.ToString(), a.UnitPrice,
        a.UnitSize, a.UnitLabel, MapTiers(a), a.Resource, a.QuotaMetric, a.MaxQuantity,
        a.CountsForBundle, a.IsActive, a.SortOrder, tenantsCount);
}
