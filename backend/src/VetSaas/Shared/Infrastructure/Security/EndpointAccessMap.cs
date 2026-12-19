using P = VetSaas.Shared.Infrastructure.Security.Permissions;

namespace VetSaas.Shared.Infrastructure.Security;

public enum AccessKind
{
    /// <summary>Sin sesión (login, portal público, salud). Si la ruta usa una empresa, la toma de X-Tenant.</summary>
    Public,
    /// <summary>Panel de plataforma: exige token de superadmin; el endpoint declara además su política (SuperAdmin/PlatformOwner).</summary>
    Platform,
    /// <summary>Cualquier usuario con sesión de clínica (datos propios o de referencia; el servicio acota).</summary>
    Authenticated,
    /// <summary>Sesión de clínica con AL MENOS UNO de los permisos indicados.</summary>
    Permission,
}

public sealed record EndpointAccess(AccessKind Kind, IReadOnlyList<string> Permissions);

/// <summary>
/// MAPA CENTRAL DE ACCESO POR ENDPOINT (ADR 0003 §6): única fuente de verdad de «quién puede llamar a qué».
/// La clave es «MÉTODO /ruta» con la plantilla tal como se registró (sin barra final). TODA ruta registrada debe figurar aquí:
/// si falta una, o el mapa nombra una que no existe, o un permiso que no está en el catálogo, la API NO arranca
/// (<see cref="EndpointAccessGuard"/>). Los módulos de pago se controlan aparte en <see cref="FeatureGateMap"/>.
/// Al crear un endpoint: agregarlo aquí con su permiso (o Public / Platform / Authenticated si de verdad corresponde).
/// </summary>
public static class EndpointAccessMap
{
    private static readonly EndpointAccess Public = new(AccessKind.Public, []);
    private static readonly EndpointAccess Platform = new(AccessKind.Platform, []);
    private static readonly EndpointAccess Authenticated = new(AccessKind.Authenticated, []);
    private static EndpointAccess Need(params string[] permissions) => new(AccessKind.Permission, permissions);

    public static readonly IReadOnlyDictionary<string, EndpointAccess> Rules = new Dictionary<string, EndpointAccess>
    {
        // ── rutas fuera de /api ──
        ["GET /health"] = Public,
        ["GET /health/ready"] = Public,
        // Cualquier /api que no exista responde 404 con el cuerpo único.
        ["* /api/{**path}"] = Public,

        // ── accounts-payable ──
        ["GET /api/accounts-payable"] = Need(P.FinanceManage),
        ["POST /api/accounts-payable"] = Need(P.FinanceManage),
        ["GET /api/accounts-payable/{id:long}"] = Need(P.FinanceManage),
        ["POST /api/accounts-payable/{id:long}/payments"] = Need(P.FinanceManage),

        // ── admin ──
        ["POST /api/admin/register"] = Need(P.UsersManage),

        // ── animals ──
        ["GET /api/animals/clinical-history"] = Need(P.PatientsManage),
        ["POST /api/animals/create"] = Need(P.PatientsManage),
        ["GET /api/animals/get"] = Need(P.CustomersView),
        ["DELETE /api/animals/hard-delete"] = Need(P.CustomersDelete),
        ["GET /api/animals/list"] = Need(P.CustomersView),
        ["GET /api/animals/quick-search"] = Need(P.CustomersView),
        ["PUT /api/animals/restore"] = Need(P.PatientsManage),
        ["DELETE /api/animals/soft-delete"] = Need(P.PatientsManage),
        ["PUT /api/animals/update"] = Need(P.PatientsManage),

        // ── appointments ──
        ["GET /api/appointments"] = Need(P.AppointmentsView),
        ["POST /api/appointments/clinical"] = Need(P.AppointmentsManage),
        ["POST /api/appointments/grooming"] = Need(P.AppointmentsManage),
        ["POST /api/appointments/surgical"] = Need(P.AppointmentsManage),
        ["DELETE /api/appointments/{id:long}"] = Need(P.AppointmentsManage),
        ["GET /api/appointments/{id:long}"] = Need(P.AppointmentsView),
        ["PATCH /api/appointments/{id:long}/assign-employee"] = Need(P.AppointmentsManage),
        ["PATCH /api/appointments/{id:long}/reschedule"] = Need(P.AppointmentsManage),
        ["PATCH /api/appointments/{id:long}/status"] = Need(P.AppointmentsManage),

        // ── attentions ──
        ["GET /api/attentions"] = Need(P.AppointmentsView),
        ["POST /api/attentions"] = Need(P.AppointmentsManage),
        ["POST /api/attentions/from-appointment"] = Need(P.AppointmentsManage),
        ["DELETE /api/attentions/{id:long}"] = Need(P.AppointmentsManage),
        ["GET /api/attentions/{id:long}"] = Need(P.AppointmentsView),
        ["PATCH /api/attentions/{id:long}/attending-employee"] = Need(P.AppointmentsManage),
        ["PATCH /api/attentions/{id:long}/status"] = Need(P.AppointmentsManage),

        // ── auth ──
        ["POST /api/auth/change-password"] = Authenticated,
        ["POST /api/auth/forgot-password"] = Public,
        ["POST /api/auth/login"] = Public,
        ["POST /api/auth/logout"] = Public,
        ["GET /api/auth/me"] = Authenticated,
        ["POST /api/auth/refresh"] = Public,
        ["POST /api/auth/reset-password"] = Public,
        ["POST /api/auth/select-branch"] = Authenticated,

        // ── branches ──
        ["GET /api/branches"] = Authenticated,
        ["POST /api/branches"] = Need(P.BranchesManage),
        ["PUT /api/branches/{id:long}"] = Need(P.BranchesManage),
        ["GET /api/branches/by-employee"] = Authenticated,
        ["GET /api/branches/{branchId:long}/preferences"] = Need(P.SettingsBranch),
        ["DELETE /api/branches/{branchId:long}/preferences/{key}"] = Need(P.SettingsBranch),
        ["PUT /api/branches/{branchId:long}/preferences/{key}"] = Need(P.SettingsBranch),

        // ── cages ──
        ["GET /api/cages"] = Need(P.HospitalizationManage),
        ["POST /api/cages"] = Need(P.HospitalizationManage),
        ["DELETE /api/cages/{id:long}"] = Need(P.HospitalizationManage),
        ["GET /api/cages/{id:long}"] = Need(P.HospitalizationManage),
        ["PUT /api/cages/{id:long}"] = Need(P.HospitalizationManage),

        // ── cash-sessions ──
        ["POST /api/cash-sessions"] = Need(P.CashOperate),
        ["GET /api/cash-sessions/active"] = Need(P.CashView),
        ["GET /api/cash-sessions/history"] = Need(P.CashHistory),
        ["GET /api/cash-sessions/{id:long}"] = Need(P.CashOperate),
        ["POST /api/cash-sessions/{id:long}/close"] = Need(P.CashOperate),
        ["POST /api/cash-sessions/{id:long}/movements"] = Need(P.CashOperate),

        // ── catalogs ──
        ["GET /api/catalogs"] = Authenticated,
        ["GET /api/catalogs/items"] = Authenticated,
        ["GET /api/catalogs/{key}"] = Authenticated,
        ["POST /api/catalogs/{key}"] = Need(P.SettingsCatalogs),
        ["PUT /api/catalogs/{key}/order"] = Need(P.SettingsCatalogs),
        ["DELETE /api/catalogs/{key}/{id:long}"] = Need(P.SettingsCatalogs),
        ["PUT /api/catalogs/{key}/{id:long}"] = Need(P.SettingsCatalogs),

        // ── clinical-attentions ──
        ["GET /api/clinical-attentions"] = Need(P.ClinicalAttend),
        ["POST /api/clinical-attentions"] = Need(P.ClinicalAttend),
        ["GET /api/clinical-attentions/active/grouped"] = Need(P.ClinicalAttend),
        ["GET /api/clinical-attentions/by-attention/{attentionId:long}"] = Need(P.ClinicalAttend),
        ["GET /api/clinical-attentions/{id:long}"] = Need(P.ClinicalAttend),
        ["PATCH /api/clinical-attentions/{id:long}"] = Need(P.ClinicalAttend),
        ["POST /api/clinical-attentions/{id:long}/laboratory-requests"] = Need(P.ClinicalAttend),
        ["POST /api/clinical-attentions/{id:long}/medication-administrations"] = Need(P.ClinicalAttend),
        ["POST /api/clinical-attentions/{id:long}/service-items"] = Need(P.ClinicalAttend),
        ["POST /api/clinical-attentions/{id:long}/surgical-orders"] = Need(P.ClinicalAttend),

        // ── clinical-services ──
        ["DELETE /api/clinical-services"] = Need(P.ClinicalCatalogs),
        ["GET /api/clinical-services"] = Authenticated,
        ["POST /api/clinical-services"] = Need(P.ClinicalCatalogs),
        ["PUT /api/clinical-services"] = Need(P.ClinicalCatalogs),
        ["PATCH /api/clinical-services/branch-activation"] = Need(P.ClinicalCatalogs),
        ["GET /api/clinical-services/detail"] = Authenticated,
        ["GET /api/clinical-services/quick-search"] = Authenticated,

        // ── customers ──
        ["POST /api/customers/create"] = Need(P.CustomersManage),
        ["GET /api/customers/get"] = Need(P.CustomersView),
        ["DELETE /api/customers/hard-delete"] = Need(P.CustomersDelete),
        ["GET /api/customers/list"] = Need(P.CustomersView),
        ["GET /api/customers/quick-search"] = Need(P.CustomersView),
        ["PUT /api/customers/restore"] = Need(P.CustomersManage),
        ["DELETE /api/customers/soft-delete"] = Need(P.CustomersManage),
        ["PUT /api/customers/update"] = Need(P.CustomersManage),

        // ── document-types ──
        ["GET /api/document-types"] = Public,

        // ── employees ──
        ["GET /api/employees"] = Need(P.EmployeesView),
        ["GET /api/employees/by-roles"] = Need(P.EmployeesView),
        ["POST /api/employees/create"] = Need(P.EmployeesManage),
        ["GET /api/employees/get"] = Need(P.EmployeesView),
        ["DELETE /api/employees/hard-delete"] = Need(P.EmployeesManage),
        ["GET /api/employees/quick-search"] = Need(P.EmployeesView),
        ["PUT /api/employees/restore"] = Need(P.EmployeesManage),
        ["DELETE /api/employees/soft-delete"] = Need(P.EmployeesManage),
        ["PUT /api/employees/update"] = Need(P.EmployeesManage),

        // ── farms ──
        ["DELETE /api/farms"] = Need(P.FieldworkManage),
        ["GET /api/farms"] = Need(P.FieldworkManage),
        ["POST /api/farms"] = Need(P.FieldworkManage),
        ["PUT /api/farms"] = Need(P.FieldworkManage),
        ["GET /api/farms/detail"] = Need(P.FieldworkManage),
        ["GET /api/farms/quick-search"] = Need(P.FieldworkManage),

        // ── fieldwork ──
        ["GET /api/fieldwork/route-days"] = Need(P.FieldworkManage),
        ["POST /api/fieldwork/route-days"] = Need(P.FieldworkManage),
        ["DELETE /api/fieldwork/tasks"] = Need(P.FieldworkManage),
        ["GET /api/fieldwork/tasks"] = Need(P.FieldworkManage),
        ["POST /api/fieldwork/tasks"] = Need(P.FieldworkManage),
        ["PUT /api/fieldwork/tasks"] = Need(P.FieldworkManage),
        ["POST /api/fieldwork/tasks/assign"] = Need(P.FieldworkManage),
        ["GET /api/fieldwork/tasks/detail"] = Need(P.FieldworkManage),
        ["GET /api/fieldwork/team-status"] = Need(P.FieldworkManage),
        ["PUT /api/fieldwork/team-status"] = Need(P.FieldworkManage),
        ["DELETE /api/fieldwork/vehicles"] = Need(P.FieldworkManage),
        ["GET /api/fieldwork/vehicles"] = Need(P.FieldworkManage),
        ["POST /api/fieldwork/vehicles"] = Need(P.FieldworkManage),
        ["PUT /api/fieldwork/vehicles"] = Need(P.FieldworkManage),
        ["GET /api/fieldwork/vehicles/detail"] = Need(P.FieldworkManage),
        ["GET /api/fieldwork/vehicles/movements"] = Need(P.FieldworkManage),
        ["GET /api/fieldwork/vehicles/pings"] = Need(P.FieldworkManage),
        ["POST /api/fieldwork/vehicles/pings"] = Need(P.FieldworkManage),
        ["GET /api/fieldwork/vehicles/quick-search"] = Need(P.FieldworkManage),
        ["GET /api/fieldwork/vehicles/stock"] = Need(P.FieldworkManage),
        ["POST /api/fieldwork/vehicles/stock/adjust"] = Need(P.FieldworkManage),
        ["DELETE /api/fieldwork/visits"] = Need(P.FieldworkManage),
        ["GET /api/fieldwork/visits"] = Need(P.FieldworkManage),
        ["POST /api/fieldwork/visits"] = Need(P.FieldworkManage),
        ["PUT /api/fieldwork/visits"] = Need(P.FieldworkManage),
        ["POST /api/fieldwork/visits/attachment"] = Need(P.FieldworkManage),
        ["PUT /api/fieldwork/visits/biosecurity"] = Need(P.FieldworkManage),
        ["GET /api/fieldwork/visits/detail"] = Need(P.FieldworkManage),
        ["POST /api/fieldwork/visits/product-usage"] = Need(P.FieldworkManage),
        ["PATCH /api/fieldwork/visits/report"] = Need(P.FieldworkManage),
        ["POST /api/fieldwork/visits/service-item"] = Need(P.FieldworkManage),
        ["PATCH /api/fieldwork/visits/status"] = Need(P.FieldworkManage),

        // ── finance ──
        ["POST /api/finance/expenses"] = Need(P.FinanceManage),
        ["POST /api/finance/transfers"] = Need(P.FinanceManage),

        // ── geo-zones ──
        ["DELETE /api/geo-zones"] = Need(P.FieldworkManage),
        ["GET /api/geo-zones"] = Need(P.FieldworkManage),
        ["POST /api/geo-zones"] = Need(P.FieldworkManage),
        ["PUT /api/geo-zones"] = Need(P.FieldworkManage),
        ["GET /api/geo-zones/detail"] = Need(P.FieldworkManage),

        // ── grooming-sessions ──
        ["GET /api/grooming-sessions"] = Need(P.GroomingManage),
        ["POST /api/grooming-sessions"] = Need(P.GroomingManage),
        ["GET /api/grooming-sessions/by-attention/{attentionId:long}"] = Need(P.GroomingManage),
        ["GET /api/grooming-sessions/{id:long}"] = Need(P.GroomingManage),
        ["PATCH /api/grooming-sessions/{id:long}"] = Need(P.GroomingManage),
        ["POST /api/grooming-sessions/{id:long}/materials"] = Need(P.GroomingManage),

        // ── audit-logs (registro de actividad) ──
        ["GET /api/audit-logs"] = Need(P.AuditView),
        ["GET /api/audit-logs/catalog"] = Need(P.AuditView),

        // ── roles ──
        ["GET /api/roles"] = Need(P.RolesManage, P.UsersManage),
        ["GET /api/roles/permissions"] = Need(P.RolesManage),
        ["POST /api/roles"] = Need(P.RolesManage),
        ["PUT /api/roles/{id:long}"] = Need(P.RolesManage),
        ["DELETE /api/roles/{id:long}"] = Need(P.RolesManage),

        // ── health ──
        ["GET /api/health"] = Public,
        ["GET /api/health/ready"] = Public,

        // ── health-plans ──
        ["DELETE /api/health-plans"] = Need(P.ClinicalCatalogs),
        ["GET /api/health-plans"] = Authenticated,
        ["POST /api/health-plans"] = Need(P.ClinicalCatalogs),
        ["PUT /api/health-plans"] = Need(P.ClinicalCatalogs),
        ["GET /api/health-plans/detail"] = Authenticated,

        // ── history ──
        ["GET /api/history/clinical/animal"] = Need(P.ClinicalHistory),
        ["GET /api/history/clinical/animals"] = Need(P.ClinicalHistory),
        ["GET /api/history/summary"] = Need(P.CustomersView),

        // ── hospitalizations ──
        ["GET /api/hospitalizations"] = Need(P.HospitalizationManage),
        ["POST /api/hospitalizations"] = Need(P.HospitalizationManage),
        ["POST /api/hospitalizations/{hospitalizationId:long}/treatment-schedules"] = Need(P.HospitalizationManage),
        ["PATCH /api/hospitalizations/{hospitalizationId:long}/treatment-schedules/{scheduleId:long}"] = Need(P.HospitalizationManage),
        ["GET /api/hospitalizations/{id:long}"] = Need(P.HospitalizationManage),
        ["PATCH /api/hospitalizations/{id:long}"] = Need(P.HospitalizationManage),
        ["POST /api/hospitalizations/{id:long}/evolution-notes"] = Need(P.HospitalizationManage),
        ["POST /api/hospitalizations/{id:long}/vitals"] = Need(P.HospitalizationManage),

        // ── inventory-movements ──
        ["GET /api/inventory-movements"] = Need(P.InventoryView),
        ["POST /api/inventory-movements/adjustment"] = Need(P.InventoryManage),
        ["GET /api/inventory-movements/batches/search"] = Need(P.InventoryView),
        ["GET /api/inventory-movements/kardex-history"] = Need(P.InventoryView),
        ["POST /api/inventory-movements/purchase"] = Need(P.InventoryManage),
        ["POST /api/inventory-movements/transfer"] = Need(P.InventoryManage),
        ["GET /api/inventory-movements/{id:long}"] = Need(P.InventoryView),

        // ── laboratories ──
        ["GET /api/laboratories"] = Authenticated,

        // ── laboratory-requests ──
        ["GET /api/laboratory-requests"] = Need(P.LaboratoryManage),
        ["POST /api/laboratory-requests"] = Need(P.LaboratoryManage),
        ["POST /api/laboratory-requests/items/{requestItemId:long}/results"] = Need(P.LaboratoryManage),
        ["GET /api/laboratory-requests/{id:long}"] = Need(P.LaboratoryManage),
        ["PATCH /api/laboratory-requests/{id:long}/status"] = Need(P.LaboratoryManage),

        // ── laboratory-tests ──
        ["GET /api/laboratory-tests"] = Authenticated,
        ["POST /api/laboratory-tests"] = Need(P.ClinicalCatalogs),
        ["PATCH /api/laboratory-tests/laboratory-activation"] = Need(P.ClinicalCatalogs),
        ["GET /api/laboratory-tests/quick-search"] = Authenticated,
        ["DELETE /api/laboratory-tests/{id:long}"] = Need(P.ClinicalCatalogs),
        ["GET /api/laboratory-tests/{id:long}"] = Authenticated,
        ["PUT /api/laboratory-tests/{id:long}"] = Need(P.ClinicalCatalogs),

        // ── operating-rooms ──
        ["GET /api/operating-rooms"] = Authenticated,

        // ── plans ──
        ["GET /api/plans"] = Authenticated,
        ["GET /api/plans/addons"] = Authenticated,
        ["POST /api/plans/quote"] = Authenticated,

        // ── platform ──
        ["GET /api/platform/addons"] = Platform,
        ["POST /api/platform/addons"] = Platform,
        ["PUT /api/platform/addons/{id:guid}"] = Platform,
        ["GET /api/platform/audit-log"] = Platform,
        ["POST /api/platform/auth/2fa/activate"] = Public,
        ["POST /api/platform/auth/2fa/setup"] = Public,
        ["POST /api/platform/auth/change-password"] = Platform,
        ["POST /api/platform/auth/forgot-password"] = Public,
        ["POST /api/platform/auth/login"] = Public,
        ["POST /api/platform/auth/logout"] = Public,
        ["GET /api/platform/auth/me"] = Platform,
        ["POST /api/platform/auth/refresh"] = Public,
        ["POST /api/platform/auth/reset-password"] = Public,
        ["POST /api/platform/billing/run-job"] = Platform,
        ["GET /api/platform/dashboard"] = Platform,
        ["GET /api/platform/me"] = Platform,
        ["GET /api/platform/payments"] = Platform,
        ["POST /api/platform/payments/{id:guid}/refund"] = Platform,
        ["GET /api/platform/plans"] = Platform,
        ["POST /api/platform/plans"] = Platform,
        ["PUT /api/platform/plans/{id:guid}"] = Platform,
        ["GET /api/platform/system"] = Platform,
        ["GET /api/platform/team"] = Platform,
        ["POST /api/platform/team"] = Platform,
        ["PUT /api/platform/team/{id:guid}"] = Platform,
        ["DELETE /api/platform/team/{id:guid}/2fa"] = Platform,
        ["POST /api/platform/team/{id:guid}/reset-password"] = Platform,
        ["GET /api/platform/tenants"] = Platform,
        ["POST /api/platform/tenants"] = Platform,
        ["GET /api/platform/tenants/{id:guid}"] = Platform,
        ["PUT /api/platform/tenants/{id:guid}"] = Platform,
        ["POST /api/platform/tenants/{id:guid}/activate"] = Platform,
        ["PUT /api/platform/tenants/{id:guid}/addons"] = Platform,
        ["GET /api/platform/tenants/{id:guid}/entitlements"] = Platform,
        ["POST /api/platform/tenants/{id:guid}/extend-trial"] = Platform,
        ["POST /api/platform/tenants/{id:guid}/impersonate"] = Platform,
        ["POST /api/platform/tenants/{id:guid}/reactivate"] = Platform,
        ["POST /api/platform/tenants/{id:guid}/revoke-sessions"] = Platform,
        ["GET /api/platform/tenants/{id:guid}/subscriptions"] = Platform,
        ["POST /api/platform/tenants/{id:guid}/suspend"] = Platform,
        ["PUT /api/platform/tenants/{id:guid}/users/{userId:long}/enabled"] = Platform,

        // ── preferences ──
        ["GET /api/preferences/company"] = Need(P.SettingsCompany),
        ["DELETE /api/preferences/company/{key}"] = Need(P.SettingsCompany),
        ["PUT /api/preferences/company/{key}"] = Need(P.SettingsCompany),
        ["GET /api/preferences/effective"] = Authenticated,
        ["GET /api/preferences/me"] = Authenticated,
        ["DELETE /api/preferences/me/{key}"] = Authenticated,
        ["PUT /api/preferences/me/{key}"] = Authenticated,

        // ── prescription-templates ──
        ["DELETE /api/prescription-templates"] = Need(P.ClinicalCatalogs),
        ["GET /api/prescription-templates"] = Authenticated,
        ["POST /api/prescription-templates"] = Need(P.ClinicalCatalogs),
        ["PUT /api/prescription-templates"] = Need(P.ClinicalCatalogs),
        ["GET /api/prescription-templates/detail"] = Authenticated,
        ["GET /api/prescription-templates/quick-search"] = Authenticated,

        // ── products ──
        ["GET /api/products"] = Need(P.InventoryView),
        ["POST /api/products/by-ids"] = Need(P.InventoryView),
        ["GET /api/products/categories"] = Need(P.InventoryView),
        ["POST /api/products/categories"] = Need(P.InventoryManage),
        ["GET /api/products/categories/get"] = Need(P.InventoryView),
        ["DELETE /api/products/categories/hard"] = Need(P.InventoryDelete),
        ["PUT /api/products/categories/restore"] = Need(P.InventoryManage),
        ["DELETE /api/products/categories/soft"] = Need(P.InventoryManage),
        ["PUT /api/products/categories/update-name"] = Need(P.InventoryManage),
        ["POST /api/products/create"] = Need(P.InventoryManage),
        ["GET /api/products/get"] = Need(P.InventoryView),
        ["DELETE /api/products/hard-delete"] = Need(P.InventoryDelete),
        ["GET /api/products/quick-search"] = Need(P.InventoryView),
        ["PUT /api/products/restore"] = Need(P.InventoryManage),
        ["DELETE /api/products/soft-delete"] = Need(P.InventoryManage),
        ["PUT /api/products/update"] = Need(P.InventoryManage),

        // ── public ──
        ["POST /api/public/appointments/request"] = Public,
        ["GET /api/public/branches"] = Public,
        ["GET /api/public/clinical-history"] = Public,
        ["GET /api/public/clinical-history/animals"] = Public,
        ["GET /api/public/company"] = Public,
        ["GET /api/public/plans"] = Public,
        ["POST /api/public/plans/quote"] = Public,
        ["POST /api/public/signup"] = Public,
        ["GET /api/public/signup/slug-available"] = Public,

        // ── reminders ──
        ["GET /api/reminders"] = Need(P.RemindersManage),
        ["POST /api/reminders"] = Need(P.RemindersManage),
        ["DELETE /api/reminders/{id:long}"] = Need(P.RemindersManage),
        ["PATCH /api/reminders/{id:long}/status"] = Need(P.RemindersManage),

        // ── reports ──
        ["* /api/reports/graphql/{**slug}"] = Need(P.ReportsView),

        // ── sales ──
        ["GET /api/sales"] = Need(P.SalesView),
        ["POST /api/sales"] = Need(P.SalesManage),
        ["GET /api/sales/billable-items"] = Need(P.SalesView),
        ["GET /api/sales/pending"] = Need(P.SalesView),
        ["GET /api/sales/{id:long}"] = Need(P.SalesView),
        ["PUT /api/sales/{id:long}"] = Need(P.SalesManage),
        ["POST /api/sales/{id:long}/details"] = Need(P.SalesManage),
        ["DELETE /api/sales/{id:long}/details/{detailId:long}"] = Need(P.SalesManage),
        ["PUT /api/sales/{id:long}/details/{detailId:long}"] = Need(P.SalesManage),
        ["POST /api/sales/{id:long}/finalize"] = Need(P.SalesManage),
        ["POST /api/sales/{id:long}/payments"] = Need(P.SalesManage),
        ["DELETE /api/sales/{id:long}/payments/{paymentId:long}"] = Need(P.SalesManage),
        ["PUT /api/sales/{id:long}/payments/{paymentId:long}"] = Need(P.SalesManage),
        ["POST /api/sales/{id:long}/void"] = Need(P.SalesVoid),

        // ── subscriptions ──
        ["POST /api/subscriptions/addons"] = Need(P.BillingManage),
        ["POST /api/subscriptions/cancel"] = Need(P.BillingManage),
        ["POST /api/subscriptions/checkout"] = Need(P.BillingManage),
        ["GET /api/subscriptions/current"] = Authenticated,
        ["GET /api/subscriptions/payments"] = Need(P.BillingManage),
        ["POST /api/subscriptions/resume"] = Need(P.BillingManage),

        // ── suppliers ──
        ["GET /api/suppliers"] = Need(P.InventoryView),
        ["POST /api/suppliers/create"] = Need(P.InventoryManage),
        ["GET /api/suppliers/get"] = Need(P.InventoryView),
        ["DELETE /api/suppliers/hard-delete"] = Need(P.InventoryDelete),
        ["GET /api/suppliers/quick-search"] = Need(P.InventoryView),
        ["PUT /api/suppliers/restore"] = Need(P.InventoryManage),
        ["DELETE /api/suppliers/soft-delete"] = Need(P.InventoryManage),
        ["PUT /api/suppliers/update"] = Need(P.InventoryManage),

        // ── surgical-orders ──
        ["GET /api/surgical-orders"] = Need(P.SurgeryOrders),
        ["POST /api/surgical-orders"] = Need(P.SurgeryOrders),
        ["GET /api/surgical-orders/pending/by-animal/{animalId:long}"] = Need(P.SurgeryOrders),
        ["DELETE /api/surgical-orders/{id:long}"] = Need(P.SurgeryOrders),
        ["GET /api/surgical-orders/{id:long}"] = Need(P.SurgeryOrders),
        ["PUT /api/surgical-orders/{id:long}"] = Need(P.SurgeryOrders),

        // ── surgical-reports ──
        ["GET /api/surgical-reports"] = Need(P.SurgeryManage),
        ["POST /api/surgical-reports"] = Need(P.SurgeryManage),
        ["GET /api/surgical-reports/by-attention/{attentionId:long}"] = Need(P.SurgeryManage),
        ["GET /api/surgical-reports/{id:long}"] = Need(P.SurgeryManage),
        ["PATCH /api/surgical-reports/{id:long}"] = Need(P.SurgeryManage),
        ["POST /api/surgical-reports/{id:long}/anesthetic-drugs"] = Need(P.SurgeryManage),
        ["POST /api/surgical-reports/{id:long}/materials"] = Need(P.SurgeryManage),
        ["POST /api/surgical-reports/{id:long}/post-operative-indications"] = Need(P.SurgeryManage),

        // ── treasury-accounts ──
        ["GET /api/treasury-accounts"] = Need(P.TreasuryView),
        ["POST /api/treasury-accounts"] = Need(P.FinanceManage),
        ["DELETE /api/treasury-accounts/{id:long}"] = Need(P.FinanceManage),
        ["GET /api/treasury-accounts/{id:long}"] = Need(P.TreasuryView),
        ["PUT /api/treasury-accounts/{id:long}"] = Need(P.FinanceManage),
        ["GET /api/treasury-accounts/{id:long}/movements"] = Need(P.FinanceManage),
        ["POST /api/treasury-accounts/{id:long}/movements"] = Need(P.FinanceManage),

        // ── user ──
        ["GET /api/user/info"] = Authenticated,
        ["PUT /api/user/{userId:long}/roles"] = Need(P.UsersManage),
        ["GET /api/user/list"] = Need(P.UsersManage),
        ["DELETE /api/user/{userId:long}"] = Need(P.UsersManage),
        ["GET /api/user/{userId:long}"] = Need(P.UsersManage),
        ["PATCH /api/user/{userId:long}/email"] = Need(P.UsersManage),
        ["PATCH /api/user/{userId:long}/status"] = Need(P.UsersManage),
    };
}
