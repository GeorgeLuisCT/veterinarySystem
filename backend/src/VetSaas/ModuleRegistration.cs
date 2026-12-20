using Microsoft.Extensions.DependencyInjection.Extensions;
using VetSaas.Modules.Audit;
using VetSaas.Modules.Billing.Application;
using VetSaas.Modules.Billing.Endpoints;
using VetSaas.Modules.Billing.Infrastructure;
using VetSaas.Modules.Branches.Application;
using VetSaas.Shared.Infrastructure.Security;
using VetSaas.Modules.Catalogs;
using VetSaas.Modules.Clinic.Application;
using VetSaas.Modules.Clinic.Endpoints;
using VetSaas.Modules.Customers.Application;
using VetSaas.Modules.Customers.Endpoints;
using VetSaas.Modules.Employees.Application;
using VetSaas.Modules.Employees.Endpoints;
using VetSaas.Modules.Finance;
using VetSaas.Modules.Fieldwork.Application;
using VetSaas.Modules.Fieldwork.Endpoints;
using VetSaas.Modules.Inventory.Application;
using VetSaas.Modules.Inventory.Endpoints;
using VetSaas.Modules.Notifications;
using VetSaas.Modules.Platform;
using VetSaas.Modules.Platform.Application;
using VetSaas.Modules.Preferences;
using VetSaas.Modules.PublicPortal;
using VetSaas.Modules.Reports;
using VetSaas.Modules.Sales.Application;
using VetSaas.Modules.Sales.Endpoints;
using VetSaas.Modules.Users.Application;
using VetSaas.Modules.Users.Endpoints;
using VetSaas.Modules.Users.Infrastructure;
using VetSaas.Shared.Infrastructure.Tenancy;

namespace VetSaas;

/// <summary>Registro de servicios y rutas de cada módulo, en un solo lugar.</summary>
public static class ModuleRegistration
{
    public static IServiceCollection AddModules(this IServiceCollection services)
    {
        // Plataforma y facturación modular
        services.AddSingleton<TotpService>();
        services.AddSingleton<BillingJobState>();
        services.AddScoped<IPlatformActor, PlatformActor>();
        services.AddScoped<IPlatformAuditService, PlatformAuditService>();
        services.AddScoped<PlanSeeder>();
        services.AddScoped<IPlanService, PlanService>();
        services.AddScoped<IAddonService, AddonService>();
        services.AddScoped<IEntitlementService, EntitlementService>();
        services.AddScoped<IPlanLimitService, PlanLimitService>();
        services.AddScoped<ISubscriptionBillingService, SubscriptionBillingService>();
        services.AddScoped<IAdminSubscriptionService, AdminSubscriptionService>();
        services.AddScoped<IBillingJobService, BillingJobService>();
        services.AddHostedService<BillingBackgroundService>();
        services.AddScoped<IPlatformService, PlatformService>();
        services.AddScoped<IPlatformAuthService, PlatformAuthService>();
        services.AddScoped<IPublicPlatformService, PublicPlatformService>();
        services.AddScoped<IPlatformTeamService, PlatformTeamService>();
        services.AddScoped<IPlatformTenantService, PlatformTenantService>();
        services.AddScoped<IPlatformSystemService, PlatformSystemService>();

        // Correo transaccional: bandeja de salida (platform.email_outbox) y envío en segundo plano
        services.AddSingleton<EmailSignal>();
        services.AddSingleton<IEmailSender, OutboxEmailSender>();
        services.AddSingleton<AppLinks>();
        services.AddScoped<ConsoleEmailTransport>();
        services.AddScoped<SmtpEmailTransport>();
        services.AddHttpClient<ResendEmailTransport>(client => client.Timeout = TimeSpan.FromSeconds(20));
        services.AddScoped<EmailTransportSelector>();
        services.AddHostedService<EmailDispatcher>();

        // Núcleo: usuarios, empleados, sucursales
        services.AddScoped<ITenantSeeder, CoreTenantSeeder>();
        services.AddScoped<IAuthService, AuthService>();
        services.TryAddSingleton<AttemptLimiter>(); // login, recuperación de contraseña y portal público
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IRoleService, RoleService>();
        services.AddAudit();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<IBranchService, BranchService>();

        // Clientes y pacientes
        services.AddScoped<ITenantSeeder, CustomerTenantSeeder>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IAnimalService, AnimalService>();

        // Inventario
        services.AddScoped<IKardexService, KardexService>();
        services.AddScoped<IInventoryConsumptionService, InventoryConsumptionService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ICategoryProductService, CategoryProductService>();
        services.AddScoped<ISupplierService, SupplierService>();
        services.AddScoped<IInventoryMovementService, InventoryMovementService>();

        // Finanzas
        services.AddScoped<IAccountMovementService, AccountMovementService>();
        services.AddScoped<IAccountPayableService, AccountPayableService>();
        services.AddScoped<IPurchasePayableRegistrar>(sp => sp.GetRequiredService<IAccountPayableService>());
        services.AddScoped<ITreasuryService, TreasuryService>();

        // Ventas y caja
        services.AddScoped<BillableServiceRegistry>();
        services.AddScoped<ISaleService, SaleService>();
        services.AddScoped<ICashSessionService, CashSessionService>();

        // Clínica: catálogos
        services.AddScoped<IClinicalServiceService, ClinicalServiceService>();
        services.AddScoped<IHealthPlanService, HealthPlanService>();
        services.AddScoped<IPrescriptionTemplateService, PrescriptionTemplateService>();
        services.AddScoped<ILaboratoryTestService, LaboratoryTestService>();

        // Clínica: agenda, recepción y consulta
        services.AddScoped<IAppointmentService, AppointmentService>();
        services.AddScoped<IAttentionService, AttentionService>();
        services.AddScoped<IClinicalAttentionService, ClinicalAttentionService>();
        services.AddScoped<VetSaas.Modules.Sales.Application.IBillableServiceAdapter, ClinicalServiceItemBillableAdapter>();
        services.AddScoped<VetSaas.Modules.Sales.Application.IBillableServiceAdapter, LaboratoryItemBillableAdapter>();

        // Clínica: hospitalización, cirugía, laboratorio, peluquería e historia
        services.AddScoped<ICageService, CageService>();
        services.AddScoped<IHospitalizationService, HospitalizationService>();
        services.AddScoped<ISurgicalOrderService, SurgicalOrderService>();
        services.AddScoped<ISurgicalReportService, SurgicalReportService>();
        services.AddScoped<ILaboratoryRequestService, LaboratoryRequestService>();
        services.AddScoped<IGroomingSessionService, GroomingSessionService>();
        services.AddScoped<VetSaas.Modules.Sales.Application.IBillableServiceAdapter, GroomingSessionBillableAdapter>();
        services.AddScoped<IMedicalRecordService, MedicalRecordService>();
        services.AddScoped<IReminderService, ReminderService>();
        services.AddScoped<IClinicalHistoryService, ClinicalHistoryService>();

        // Trabajo de campo
        services.AddScoped<IGeoZoneService, GeoZoneService>();
        services.AddScoped<IFarmService, FarmService>();
        services.AddScoped<IVehicleService, VehicleService>();
        services.AddScoped<IFieldVisitService, FieldVisitService>();
        services.AddScoped<IFieldTaskService, FieldTaskService>();
        services.AddScoped<IFieldRouteService, FieldRouteService>();
        services.AddScoped<ITeamStatusService, TeamStatusService>();

        // Reportes (GraphQL)
        services.AddReports();

        // Portal público (anónimo, empresa resuelta por cabecera/parámetro/subdominio)
        services.AddPublicPortal();

        // Preferencias (persona, sucursal y empresa)
        services.AddPreferences();

        // Catálogos editables (listas de negocio)
        services.AddCatalogs();

        return services;
    }

    public static void MapModules(this WebApplication web)
    {
        // Todos los módulos cuelgan de un grupo sin prefijo para aplicar filtros comunes a cada endpoint: el alcance por sucursal de
        // los registros pedidos por id y de las referencias del cuerpo (BranchRecordFilter, ver docs/autorizacion.md).
        // Va primero (antes de la validación del cuerpo de cada endpoint): un registro de otra sede responde 404 siempre igual.
        RouteGroupBuilder app = web.MapGroup("");
        ((IEndpointConventionBuilder)app).Add(endpoint => endpoint.FilterFactories.Insert(0, BranchRecordFilter.Factory));
        app.MapPlatformEndpoints();
        app.MapPublicPlatformEndpoints();
        app.MapBillingEndpoints();
        app.MapUserEndpoints();
        app.MapAuditEndpoints();
        app.MapEmployeeEndpoints();
        app.MapCustomerEndpoints();
        app.MapInventoryEndpoints();
        app.MapFinanceEndpoints();
        app.MapSalesEndpoints();
        app.MapClinicCatalogEndpoints();
        app.MapClinicCareEndpoints();
        app.MapClinicProcedureEndpoints();
        app.MapFieldworkEndpoints();
        app.MapReportsEndpoints();
        app.MapPublicPortalEndpoints();
        app.MapPreferencesEndpoints();
        app.MapCatalogEndpoints();
    }
}
