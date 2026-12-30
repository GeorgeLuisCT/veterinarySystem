namespace VetSaas.Shared.Infrastructure.Security;

/// <summary>Un permiso del catálogo: código <c>modulo.accion</c>, grupo y texto para la pantalla de roles.</summary>
public sealed record PermissionInfo(string Code, string Group, string Label);

/// <summary>
/// CATÁLOGO ÚNICO DE PERMISOS (ADR 0003 §6). Cada endpoint de negocio exige alguno de estos códigos en
/// <see cref="EndpointAccessMap"/>; los roles de cada clínica son conjuntos editables de estos códigos.
/// Para agregar uno: declararlo aquí, sumarlo a <see cref="All"/>, decidir qué roles semilla lo traen
/// (<see cref="SystemRoles"/>) y usarlo en el mapa.
/// </summary>
public static class Permissions
{
    public const string AppointmentsView = "appointments.view";
    public const string AppointmentsManage = "appointments.manage";
    public const string RemindersManage = "reminders.manage";

    public const string CustomersView = "customers.view";
    public const string CustomersManage = "customers.manage";
    public const string PatientsManage = "patients.manage";
    public const string CustomersDelete = "customers.delete";

    public const string ClinicalAttend = "clinical.attend";
    public const string ClinicalHistory = "clinical.history";
    public const string ClinicalCatalogs = "clinical.catalogs";
    public const string HospitalizationManage = "hospitalization.manage";
    public const string SurgeryOrders = "surgery.orders";
    public const string SurgeryManage = "surgery.manage";
    public const string LaboratoryManage = "laboratory.manage";
    public const string GroomingManage = "grooming.manage";
    public const string FieldworkManage = "fieldwork.manage";

    public const string SalesView = "sales.view";
    public const string SalesManage = "sales.manage";
    public const string SalesVoid = "sales.void";
    public const string CashView = "cash.view";
    public const string CashOperate = "cash.operate";
    public const string CashHistory = "cash.history";
    public const string TreasuryView = "treasury.view";
    public const string FinanceManage = "finance.manage";

    public const string InventoryView = "inventory.view";
    public const string InventoryManage = "inventory.manage";
    public const string InventoryDelete = "inventory.delete";

    public const string ReportsView = "reports.view";

    public const string EmployeesView = "employees.view";
    public const string EmployeesManage = "employees.manage";
    public const string UsersManage = "users.manage";
    public const string RolesManage = "roles.manage";
    public const string BranchesManage = "branches.manage";
    public const string SettingsCompany = "settings.company";
    public const string SettingsBranch = "settings.branch";
    public const string SettingsCatalogs = "settings.catalogs";
    public const string BillingManage = "billing.manage";
    public const string AuditView = "audit.view";

    public static readonly IReadOnlyList<PermissionInfo> All =
    [
        new(AppointmentsView, "Agenda", "Ver citas y recepción"),
        new(AppointmentsManage, "Agenda", "Crear, reprogramar y cancelar citas; registrar llegadas"),
        new(RemindersManage, "Agenda", "Gestionar recordatorios"),

        new(CustomersView, "Clientes y pacientes", "Ver clientes y pacientes"),
        new(CustomersManage, "Clientes y pacientes", "Crear y editar clientes"),
        new(PatientsManage, "Clientes y pacientes", "Crear y editar pacientes"),
        new(CustomersDelete, "Clientes y pacientes", "Eliminar definitivamente clientes y pacientes"),

        new(ClinicalAttend, "Clínica", "Atender consultas"),
        new(ClinicalHistory, "Clínica", "Ver la historia clínica"),
        new(ClinicalCatalogs, "Clínica", "Editar servicios, planes de salud, recetas y exámenes"),
        new(HospitalizationManage, "Clínica", "Hospitalización y jaulas"),
        new(SurgeryOrders, "Clínica", "Órdenes de cirugía"),
        new(SurgeryManage, "Clínica", "Reportes de quirófano"),
        new(LaboratoryManage, "Clínica", "Solicitudes y resultados de laboratorio"),
        new(GroomingManage, "Clínica", "Peluquería"),
        new(FieldworkManage, "Clínica", "Veterinaria de campo"),

        new(SalesView, "Ventas y caja", "Ver ventas"),
        new(SalesManage, "Ventas y caja", "Registrar ventas y cobros"),
        new(SalesVoid, "Ventas y caja", "Anular ventas"),
        new(CashView, "Ventas y caja", "Ver la caja abierta"),
        new(CashOperate, "Ventas y caja", "Abrir, cerrar y mover la caja"),
        new(CashHistory, "Ventas y caja", "Ver el historial de cierres"),
        new(TreasuryView, "Finanzas", "Ver cuentas de tesorería"),
        new(FinanceManage, "Finanzas", "Tesorería, egresos, transferencias y cuentas por pagar"),

        new(InventoryView, "Inventario", "Ver productos, proveedores y movimientos"),
        new(InventoryManage, "Inventario", "Gestionar productos, proveedores, compras y ajustes"),
        new(InventoryDelete, "Inventario", "Eliminar definitivamente productos, categorías y proveedores"),

        new(ReportsView, "Reportes", "Ver reportes"),

        new(EmployeesView, "Administración", "Ver empleados"),
        new(EmployeesManage, "Administración", "Gestionar empleados"),
        new(UsersManage, "Administración", "Gestionar usuarios y sus roles"),
        new(RolesManage, "Administración", "Gestionar roles y permisos"),
        new(BranchesManage, "Administración", "Crear y editar sucursales"),
        new(SettingsCompany, "Administración", "Preferencias de la empresa"),
        new(SettingsBranch, "Administración", "Preferencias de la sucursal"),
        new(SettingsCatalogs, "Administración", "Editar catálogos"),
        new(BillingManage, "Administración", "Plan y facturación de la suscripción"),
        new(AuditView, "Administración", "Ver el registro de actividad"),
    ];

    public static readonly IReadOnlySet<string> Codes = All.Select(p => p.Code).ToHashSet(StringComparer.Ordinal);

    public static bool Exists(string code) => Codes.Contains(code);
}

/// <summary>Un rol semilla: lo crea el sistema en cada clínica con estos permisos; la clínica puede editarlos.</summary>
public sealed record SystemRoleInfo(string Code, string Name, string Description, IReadOnlyList<string> Permissions);

/// <summary>
/// Roles semilla (antes el enum <c>RoleName</c>). Sus permisos iniciales reproducen exactamente lo que cada rol podía hacer
/// con las reglas por rol anteriores. El administrador tiene siempre todos los permisos y no se edita (evita quedar fuera).
/// </summary>
public static class SystemRoles
{
    public const string Admin = "ROLE_ADMIN";
    public const string User = "ROLE_USER";
    public const string Veterinarian = "ROLE_VETERINARIAN";
    public const string Assistant = "ROLE_ASSISTANT";
    public const string Receptionist = "ROLE_RECEPTIONIST";
    public const string Manager = "ROLE_MANAGER";
    public const string Groomer = "ROLE_GROOMER";
    public const string Supervisor = "ROLE_SUPERVISOR";
    public const string Warehouse = "ROLE_WAREHOUSE";
    public const string Cashier = "ROLE_CASHIER";

    private static readonly string[] Everyone =
    [
        Permissions.AppointmentsView, Permissions.AppointmentsManage, Permissions.CustomersView, Permissions.EmployeesView,
        Permissions.InventoryView, Permissions.SurgeryOrders,
    ];

    private static string[] With(params string[] extra) => [.. Everyone, .. extra];

    public static readonly IReadOnlyList<SystemRoleInfo> All =
    [
        new(Admin, "Administrador", "Acceso total a la clínica", Permissions.All.Select(p => p.Code).ToList()),
        new(Manager, "Gerente", "Supervisa la operación de la clínica", With(
            Permissions.RemindersManage, Permissions.CustomersManage, Permissions.PatientsManage, Permissions.CustomersDelete,
            Permissions.ClinicalAttend, Permissions.ClinicalHistory, Permissions.ClinicalCatalogs, Permissions.HospitalizationManage,
            Permissions.SurgeryManage, Permissions.LaboratoryManage, Permissions.GroomingManage, Permissions.FieldworkManage,
            Permissions.SalesView, Permissions.SalesManage, Permissions.SalesVoid, Permissions.CashView, Permissions.CashOperate,
            Permissions.CashHistory, Permissions.TreasuryView, Permissions.InventoryManage, Permissions.InventoryDelete,
            Permissions.ReportsView, Permissions.EmployeesManage, Permissions.SettingsBranch, Permissions.SettingsCatalogs)),
        new(Veterinarian, "Veterinario", "Consultas, historia clínica y trabajo de campo", With(
            Permissions.RemindersManage, Permissions.PatientsManage, Permissions.ClinicalAttend, Permissions.ClinicalHistory,
            Permissions.ClinicalCatalogs, Permissions.HospitalizationManage, Permissions.SurgeryManage, Permissions.LaboratoryManage,
            Permissions.FieldworkManage)),
        new(Assistant, "Asistente", "Apoya al veterinario", With(
            Permissions.RemindersManage, Permissions.ClinicalAttend, Permissions.ClinicalHistory, Permissions.HospitalizationManage,
            Permissions.SurgeryManage, Permissions.LaboratoryManage)),
        new(Receptionist, "Recepcionista", "Agenda, clientes, cobros y peluquería", With(
            Permissions.RemindersManage, Permissions.CustomersManage, Permissions.PatientsManage, Permissions.GroomingManage,
            Permissions.SalesView, Permissions.SalesManage, Permissions.CashView)),
        new(Cashier, "Cajero", "Ventas y caja", With(
            Permissions.SalesView, Permissions.SalesManage, Permissions.CashView, Permissions.CashOperate, Permissions.TreasuryView)),
        new(Groomer, "Peluquero", "Peluquería", With(Permissions.GroomingManage)),
        new(Warehouse, "Encargado de almacén", "Inventario", With(Permissions.InventoryManage)),
        new(Supervisor, "Supervisor", "Permisos intermedios", With()),
        new(User, "Usuario", "Acceso básico", With()),
    ];

    public static SystemRoleInfo? Find(string code) => All.FirstOrDefault(r => r.Code == code);

    public static bool IsAdmin(string code) => code == Admin;
}
