using Microsoft.Extensions.Configuration;
using VetSaas.Modules.Billing.Application;
using VetSaas.Modules.Billing.Domain;
using VetSaas.Shared.Application;
using VetSaas.Shared.Infrastructure.Security;

namespace VetSaas.Tests;

/// <summary>Pruebas unitarias de precios modulares: normalización, descuento por paquete, ciclo anual, prorrateo, entitlements y mapa de módulos.</summary>
public class PricingTests
{
    private static Plan Clinica() => new()
    {
        Code = "clinica",
        Name = "Clínica",
        MonthlyPrice = 79m,
        Currency = "PEN",
        MaxUsers = 3,
        MaxBranches = 1,
        YearlyMonths = 10,
        BundleMinAddons = 3,
        BundleDiscountPercent = 10m,
    };

    private static List<Addon> Catalog() =>
    [
        new()
        {
            Code = "extra_users", Name = "Usuarios adicionales", Category = AddonCategories.Capacity,
            Resource = CapacityResources.Users, PricingModel = AddonPricingModel.PerUnit,
            UnitPrice = 15m, UnitSize = 5, UnitLabel = "usuarios", SortOrder = 10,
        },
        new()
        {
            Code = "extra_branches", Name = "Sucursales adicionales", Category = AddonCategories.Capacity,
            Resource = CapacityResources.Branches, PricingModel = AddonPricingModel.PerUnit,
            UnitPrice = 39m, UnitSize = 1, UnitLabel = "sucursales", MaxQuantity = 50, SortOrder = 20,
        },
        new()
        {
            Code = FeatureKeys.Fieldwork, Name = "Veterinaria de campo", Category = AddonCategories.Feature,
            PricingModel = AddonPricingModel.Flat, UnitPrice = 39m, CountsForBundle = true, SortOrder = 30,
        },
        new()
        {
            Code = FeatureKeys.Grooming, Name = "Peluquería", Category = AddonCategories.Feature,
            PricingModel = AddonPricingModel.Flat, UnitPrice = 19m, CountsForBundle = true, SortOrder = 40,
        },
        new()
        {
            Code = FeatureKeys.Hospitalization, Name = "Hospitalización y quirófano", Category = AddonCategories.Feature,
            PricingModel = AddonPricingModel.Flat, UnitPrice = 29m, CountsForBundle = true, SortOrder = 50,
        },
        new()
        {
            Code = FeatureKeys.Laboratory, Name = "Laboratorio", Category = AddonCategories.Feature,
            PricingModel = AddonPricingModel.Flat, UnitPrice = 19m, CountsForBundle = true, SortOrder = 60,
        },
        new()
        {
            Code = FeatureKeys.AdvancedReports, Name = "Reportes avanzados", Category = AddonCategories.Feature,
            PricingModel = AddonPricingModel.Flat, UnitPrice = 29m, CountsForBundle = true, SortOrder = 70,
        },
        new()
        {
            Code = FeatureKeys.OnlineBooking, Name = "Citas en línea", Category = AddonCategories.Feature,
            PricingModel = AddonPricingModel.Flat, UnitPrice = 19m, CountsForBundle = true, SortOrder = 80, IsActive = false,
        },
        new()
        {
            Code = "sms_pack", Name = "Recordatorios SMS", Category = AddonCategories.Feature,
            QuotaMetric = "sms_sent", PricingModel = AddonPricingModel.Levels, UnitLabel = "mensajes",
            CountsForBundle = true, SortOrder = 90,
            Tiers = [new() { UpTo = 100, Price = 15m }, new() { UpTo = 500, Price = 49m }],
        },
        new()
        {
            Code = "graduated_users", Name = "Usuarios por tramos", Category = AddonCategories.Capacity,
            Resource = CapacityResources.Users, PricingModel = AddonPricingModel.Graduated,
            UnitLabel = "usuarios", SortOrder = 95,
            Tiers = [new() { UpTo = 10, Price = 4m }, new() { UpTo = null, Price = 2m }],
        },
    ];

    private static QuoteDto Quote(params (string Code, int Qty)[] selection) =>
        PricingCalculator.Quote(Clinica(), Catalog(), selection.Select(s => new AddonSelectionDto(s.Code, s.Qty)), BillingCycle.Monthly).Quote;

    [Fact]
    public void Clinica_sin_modulos_paga_solo_plan_base()
    {
        QuoteDto q = Quote();
        Assert.Equal(79m, q.Subtotal);
        Assert.Equal(0m, q.BundleDiscount);
        Assert.Equal(79m, q.Monthly);
        Assert.Equal(79m, q.PeriodTotal);
    }

    [Fact]
    public void Usuarios_extra_se_normalizan_al_bloque_de_cinco_y_flat_a_uno()
    {
        (QuoteDto q, List<AddonSelectionDto> normalized) = PricingCalculator.Quote(
            Clinica(), Catalog(),
            [new("extra_users", 7), new("grooming", 4)],
            BillingCycle.Monthly);

        Assert.Equal(10, normalized.Single(n => n.Code == "extra_users").Quantity);
        Assert.Equal(1, normalized.Single(n => n.Code == "grooming").Quantity);
        Assert.Equal(30m, q.Lines.Single(l => l.Code == "extra_users").Monthly);
        Assert.Equal(19m, q.Lines.Single(l => l.Code == "grooming").Monthly);
    }

    [Fact]
    public void Tramos_graduados_cuentan_desde_lo_incluido_en_el_plan_base()
    {
        // Plan base incluye 3 usuarios. Agregar 10 usuarios extra ocupa del 4 al 13:
        // usuarios 4..10 = 7 a S/ 4 (S/ 28) + usuarios 11..13 = 3 a S/ 2 (S/ 6) = S/ 34.
        QuoteDto q = Quote(("graduated_users", 10));
        Assert.Equal(34m, q.Lines.Single(l => l.Code == "graduated_users").Monthly);
    }

    [Fact]
    public void Tres_modulos_de_funcionalidad_aplican_descuento_de_10_por_ciento_solo_sobre_ellos()
    {
        QuoteDto q = Quote(
            (FeatureKeys.Fieldwork, 1),
            (FeatureKeys.Grooming, 1),
            (FeatureKeys.Hospitalization, 1),
            ("extra_branches", 1));

        decimal featuresSum = 39m + 19m + 29m;
        decimal expectedDiscount = Math.Round(featuresSum * 0.10m, 2, MidpointRounding.AwayFromZero);

        Assert.Equal(79m + featuresSum + 39m, q.Subtotal);
        Assert.Equal(expectedDiscount, q.BundleDiscount);
        Assert.Equal(q.Subtotal - expectedDiscount, q.Monthly);
    }

    [Fact]
    public void Dos_modulos_de_funcionalidad_no_reciben_descuento_por_paquete()
    {
        QuoteDto q = Quote((FeatureKeys.Grooming, 1), (FeatureKeys.Laboratory, 1), ("extra_users", 5));
        Assert.Equal(0m, q.BundleDiscount);
        Assert.Equal(79m + 19m + 19m + 15m, q.Monthly);
    }

    [Fact]
    public void Ciclo_anual_cobra_diez_meses_ya_con_descuento_por_paquete()
    {
        QuoteDto q = PricingCalculator.Quote(
            Clinica(), Catalog(),
            [new(FeatureKeys.Fieldwork, 1), new(FeatureKeys.Grooming, 1), new(FeatureKeys.Laboratory, 1)],
            BillingCycle.Yearly).Quote;

        decimal features = 39m + 19m + 19m; // 77
        decimal discount = 7.70m;
        decimal monthly = 79m + features - discount; // 148.30

        Assert.Equal(10, q.PeriodMonths);
        Assert.Equal(monthly, q.Monthly);
        Assert.Equal(monthly * 10m, q.PeriodTotal);
    }

    [Fact]
    public void Modulo_retirado_nivel_invalido_y_tope_maximo_se_rechazan()
    {
        Assert.Throws<BadRequestException>(() => Quote((FeatureKeys.OnlineBooking, 1)));
        Assert.Throws<BadRequestException>(() => Quote(("sms_pack", 250)));
        Assert.Throws<BadRequestException>(() => Quote(("extra_branches", 51)));
    }

    [Fact]
    public void Quien_ya_tiene_un_modulo_retirado_puede_conservarlo_al_renovar()
    {
        QuoteDto q = PricingCalculator.Quote(
            Clinica(), Catalog(),
            [new(FeatureKeys.OnlineBooking, 1)],
            BillingCycle.Monthly,
            new HashSet<string> { FeatureKeys.OnlineBooking }).Quote;

        Assert.Equal(79m + 19m, q.Monthly);
    }

    [Fact]
    public void Prorrateo_cobra_exactamente_la_fraccion_restante_y_cero_al_bajar()
    {
        var start = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var end = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Unspecified); // 30 días
        var midpoint = new DateTime(2026, 11, 16, 0, 0, 0, DateTimeKind.Unspecified); // 15 días restantes

        // Sube S/ 30 a mitad de período → cobra S/ 15
        Assert.Equal(15m, PricingCalculator.Prorate(79m, 109m, start, end, midpoint));

        // Al inicio del período → cobra el total del incremento
        Assert.Equal(30m, PricingCalculator.Prorate(79m, 109m, start, end, start));

        // Baja de precio → nunca cobra ni acredita inmediato (0)
        Assert.Equal(0m, PricingCalculator.Prorate(109m, 79m, start, end, midpoint));

        // Período ya vencido → 0
        Assert.Equal(0m, PricingCalculator.Prorate(79m, 109m, start, end, end.AddDays(1)));
    }

    private static readonly IConfiguration EmptyConfig = new ConfigurationBuilder().Build();

    [Fact]
    public void Entitlements_suma_capacidad_y_habilita_solo_modulos_contratados()
    {
        List<TenantAddon> owned =
        [
            new() { AddonCode = "extra_users", Quantity = 5 },
            new() { AddonCode = "extra_branches", Quantity = 2 },
            new() { AddonCode = FeatureKeys.Grooming, Quantity = 1 },
            new() { AddonCode = "sms_pack", Quantity = 500 },
        ];

        Entitlements ent = EntitlementService.Compute(Clinica(), owned, Catalog(), isTrial: false, EmptyConfig);

        Assert.False(ent.IsTrial);
        Assert.Equal(8, ent.Limit(CapacityResources.Users));     // 3 + 5
        Assert.Equal(3, ent.Limit(CapacityResources.Branches));  // 1 + 2
        Assert.True(ent.Has(FeatureKeys.Grooming));
        Assert.False(ent.Has(FeatureKeys.Fieldwork));
        Assert.Equal(500, ent.Quota("sms_sent"));
    }

    [Fact]
    public void En_prueba_gratis_habilita_todos_los_modulos_activos_y_limites_holgados()
    {
        Entitlements ent = EntitlementService.Compute(Clinica(), [], Catalog(), isTrial: true, EmptyConfig);

        Assert.True(ent.IsTrial);
        Assert.True(ent.Has(FeatureKeys.Fieldwork));
        Assert.True(ent.Has(FeatureKeys.Grooming));
        Assert.True(ent.Has(FeatureKeys.Hospitalization));
        Assert.True(ent.Has(FeatureKeys.Laboratory));
        Assert.True(ent.Has(FeatureKeys.AdvancedReports));
        Assert.False(ent.Has(FeatureKeys.OnlineBooking)); // inactivo en este catálogo de prueba
        Assert.Equal(20, ent.Limit(CapacityResources.Users));
        Assert.Equal(3, ent.Limit(CapacityResources.Branches));
    }

    [Theory]
    [InlineData("POST", "/api/fieldwork/visits", FeatureKeys.Fieldwork, true)]
    [InlineData("GET", "/api/fieldwork/visits", FeatureKeys.Fieldwork, false)]
    [InlineData("POST", "/api/farms", FeatureKeys.Fieldwork, true)]
    [InlineData("POST", "/api/geo-zones", FeatureKeys.Fieldwork, true)]
    [InlineData("POST", "/api/grooming-sessions", FeatureKeys.Grooming, true)]
    [InlineData("GET", "/api/grooming-sessions", FeatureKeys.Grooming, false)]
    [InlineData("POST", "/api/hospitalizations", FeatureKeys.Hospitalization, true)]
    [InlineData("POST", "/api/cages", FeatureKeys.Hospitalization, true)]
    [InlineData("POST", "/api/surgical-reports", FeatureKeys.Hospitalization, true)]
    [InlineData("POST", "/api/laboratory-requests", FeatureKeys.Laboratory, true)]
    [InlineData("POST", "/api/laboratory-tests", FeatureKeys.Laboratory, true)]
    [InlineData("POST", "/api/reports/graphql", FeatureKeys.AdvancedReports, true)]
    [InlineData("GET", "/api/reports/graphql", FeatureKeys.AdvancedReports, true)]
    [InlineData("POST", "/api/public/appointments/request", FeatureKeys.OnlineBooking, true)]
    public void FeatureGateMap_protege_cada_ruta_y_permite_get_salvo_reportes(
        string method, string path, string expectedFeature, bool expectedBlocked)
    {
        FeatureGate? gate = FeatureGateMap.Find(method, path);
        Assert.NotNull(gate);
        Assert.Equal(expectedFeature, gate!.Feature);
        Assert.Equal(expectedBlocked, FeatureGateMap.IsBlockedWhenDisabled(gate, method));
    }

    [Theory]
    [InlineData("GET", "/api/customers/list")]
    [InlineData("POST", "/api/sales")]
    [InlineData("GET", "/api/public/company")]
    [InlineData("GET", "/api/public/appointments/request")]
    public void Rutas_del_plan_base_no_se_bloquean(string method, string path)
    {
        Assert.Null(FeatureGateMap.Find(method, path));
    }

    [Fact]
    public void Tarjetas_simuladas_validan_luhn_y_respuestas_de_prueba()
    {
        Assert.Equal(("4242", null), SubscriptionBillingService.ValidateAndChargeCard("4242 4242 4242 4242"));
        Assert.Equal(("0002", "card_declined"), SubscriptionBillingService.ValidateAndChargeCard("4000000000000002"));
        Assert.Equal(("9995", "insufficient_funds"), SubscriptionBillingService.ValidateAndChargeCard("4000000000009995"));
        Assert.Throws<BadRequestException>(() => SubscriptionBillingService.ValidateAndChargeCard("1234567890123456"));
    }
}
