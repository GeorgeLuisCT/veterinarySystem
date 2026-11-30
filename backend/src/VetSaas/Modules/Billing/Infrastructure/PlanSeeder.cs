using Microsoft.EntityFrameworkCore;
using VetSaas.Modules.Billing.Application;
using VetSaas.Modules.Billing.Domain;
using VetSaas.Modules.Platform.Application;
using VetSaas.Modules.Platform.Domain;
using VetSaas.Shared.Infrastructure.Persistence;
using VetSaas.Shared.Infrastructure.Tenancy;

namespace VetSaas.Modules.Billing.Infrastructure;

/// <summary>
/// Siembra de forma idempotente el plan base «Clínica» y el catálogo inicial de módulos en el schema «platform».
/// Solo crea lo que falta por código; los precios y textos ya existentes no se sobreescriben porque se gestionan en el panel.
/// </summary>
public sealed class PlanSeeder
{
    public const string DefaultPlanCode = "clinica";

    private readonly PlatformDbContext _db;
    private readonly ILogger<PlanSeeder> _logger;

    public PlanSeeder(PlatformDbContext db, ILogger<PlanSeeder> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken ct = default)
    {
        DateTime now = PlatformTime.UtcNow();
        bool createdPlan = false;

        if (!await _db.Plans.AnyAsync(p => p.Code == DefaultPlanCode, ct))
        {
            _db.Plans.Add(new Plan
            {
                Code = DefaultPlanCode,
                Name = "Clínica",
                MonthlyPrice = 79m,
                Currency = "PEN",
                MaxUsers = 3,
                MaxBranches = 1,
                YearlyMonths = 10,
                BundleMinAddons = 3,
                BundleDiscountPercent = 10m,
                SupportLevel = "email",
                Highlighted = true,
                IsActive = true,
                SortOrder = 1,
                Features =
                [
                    "patients", "customers", "appointments", "clinical_attentions",
                    "medical_records", "reminders", "inventory", "sales", "cashbox",
                    "finance", "employees", "public_portal_history",
                ],
                CreatedAt = now,
                UpdatedAt = now,
            });
            createdPlan = true;
        }

        HashSet<string> existingCodes = (await _db.Addons.Select(a => a.Code).ToListAsync(ct)).ToHashSet();
        List<Addon> missing = InitialCatalog(now).Where(a => !existingCodes.Contains(a.Code)).ToList();
        if (missing.Count > 0)
            _db.Addons.AddRange(missing);

        if (createdPlan || missing.Count > 0)
            await _db.SaveChangesAsync(ct);

        if (missing.Count > 0)
        {
            _logger.LogInformation("Catálogo de precios modulares inicializado: {Count} módulos creados.", missing.Count);

            // Clínicas activas preexistentes (sin suscripción ni módulos asignados aún, p. ej. coryvet/patitas)
            // conservan todos los módulos de funcionalidad para no perder acceso tras activar el control modular.
            await BackfillLegacyActiveTenantsAsync(now, ct);
        }
    }

    private async Task BackfillLegacyActiveTenantsAsync(DateTime now, CancellationToken ct)
    {
        List<Tenant> legacyActive = await _db.Tenants
            .Where(t => t.Status == TenantStatus.ACTIVE && t.TrialEndsAt == null)
            .ToListAsync(ct);

        if (legacyActive.Count == 0) return;

        List<string> featureCodes = await _db.Addons.AsNoTracking()
            .Where(a => a.IsActive && a.Category == AddonCategories.Feature)
            .Select(a => a.Code)
            .ToListAsync(ct);

        int backfilled = 0;
        foreach (Tenant tenant in legacyActive)
        {
            bool hasSubs = await _db.Subscriptions.AnyAsync(s => s.TenantId == tenant.Id, ct);
            bool hasAddons = await _db.TenantAddons.AnyAsync(a => a.TenantId == tenant.Id, ct);
            if (hasSubs || hasAddons) continue;

            foreach (string code in featureCodes)
            {
                _db.TenantAddons.Add(new TenantAddon
                {
                    TenantId = tenant.Id,
                    AddonCode = code,
                    Quantity = 1,
                    Source = "legacy_plan",
                    StartedAt = now,
                    UpdatedAt = now,
                });
            }
            backfilled++;
        }

        if (backfilled > 0)
        {
            await _db.SaveChangesAsync(ct);
            _logger.LogInformation("Módulos iniciales asignados a {Count} clínica(s) activa(s) preexistente(s).", backfilled);
        }
    }

    private static IEnumerable<Addon> InitialCatalog(DateTime now) =>
    [
        new()
        {
            Code = "extra_users",
            Name = "Usuarios adicionales",
            Description = "Cuentas adicionales para el equipo de la clínica, en bloques de 5 usuarios activos.",
            Category = AddonCategories.Capacity,
            Resource = CapacityResources.Users,
            PricingModel = AddonPricingModel.PerUnit,
            UnitPrice = 15m,
            UnitSize = 5,
            UnitLabel = "usuarios",
            CountsForBundle = false,
            IsActive = true,
            SortOrder = 10,
            CreatedAt = now,
            UpdatedAt = now,
        },
        new()
        {
            Code = "extra_branches",
            Name = "Sucursales adicionales",
            Description = "Sedes adicionales con operación independiente y gestión consolidada.",
            Category = AddonCategories.Capacity,
            Resource = CapacityResources.Branches,
            PricingModel = AddonPricingModel.PerUnit,
            UnitPrice = 39m,
            UnitSize = 1,
            UnitLabel = "sucursales",
            MaxQuantity = 50,
            CountsForBundle = false,
            IsActive = true,
            SortOrder = 20,
            CreatedAt = now,
            UpdatedAt = now,
        },
        new()
        {
            Code = FeatureKeys.Fieldwork,
            Name = "Veterinaria de campo",
            Description = "Gestión de zonas geográficas, fincas, vehículos, stock móvil, visitas, tareas y rutas de campo.",
            Category = AddonCategories.Feature,
            PricingModel = AddonPricingModel.Flat,
            UnitPrice = 39m,
            UnitSize = 1,
            UnitLabel = "",
            CountsForBundle = true,
            IsActive = true,
            SortOrder = 30,
            CreatedAt = now,
            UpdatedAt = now,
        },
        new()
        {
            Code = FeatureKeys.Grooming,
            Name = "Peluquería",
            Description = "Sesiones de peluquería y estética canina/felina con control de materiales y facturación.",
            Category = AddonCategories.Feature,
            PricingModel = AddonPricingModel.Flat,
            UnitPrice = 19m,
            UnitSize = 1,
            UnitLabel = "",
            CountsForBundle = true,
            IsActive = true,
            SortOrder = 40,
            CreatedAt = now,
            UpdatedAt = now,
        },
        new()
        {
            Code = FeatureKeys.Hospitalization,
            Name = "Hospitalización y quirófano",
            Description = "Jaulas, internamientos, notas de evolución, signos vitales, tratamientos y reportes quirúrgicos.",
            Category = AddonCategories.Feature,
            PricingModel = AddonPricingModel.Flat,
            UnitPrice = 29m,
            UnitSize = 1,
            UnitLabel = "",
            CountsForBundle = true,
            IsActive = true,
            SortOrder = 50,
            CreatedAt = now,
            UpdatedAt = now,
        },
        new()
        {
            Code = FeatureKeys.Laboratory,
            Name = "Laboratorio",
            Description = "Catálogo de pruebas de laboratorio, solicitudes y registro de resultados clínicos.",
            Category = AddonCategories.Feature,
            PricingModel = AddonPricingModel.Flat,
            UnitPrice = 19m,
            UnitSize = 1,
            UnitLabel = "",
            CountsForBundle = true,
            IsActive = true,
            SortOrder = 60,
            CreatedAt = now,
            UpdatedAt = now,
        },
        new()
        {
            Code = FeatureKeys.AdvancedReports,
            Name = "Reportes avanzados",
            Description = "Panel analítico consolidado por módulo (ventas, clínica, inventario, caja, finanzas y campo).",
            Category = AddonCategories.Feature,
            PricingModel = AddonPricingModel.Flat,
            UnitPrice = 29m,
            UnitSize = 1,
            UnitLabel = "",
            CountsForBundle = true,
            IsActive = true,
            SortOrder = 70,
            CreatedAt = now,
            UpdatedAt = now,
        },
        new()
        {
            Code = FeatureKeys.OnlineBooking,
            Name = "Citas en línea",
            Description = "Reserva de citas por internet desde el portal público de la clínica.",
            Category = AddonCategories.Feature,
            PricingModel = AddonPricingModel.Flat,
            UnitPrice = 19m,
            UnitSize = 1,
            UnitLabel = "",
            CountsForBundle = true,
            IsActive = true,
            SortOrder = 80,
            CreatedAt = now,
            UpdatedAt = now,
        },
    ];
}
