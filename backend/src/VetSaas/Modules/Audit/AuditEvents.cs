namespace VetSaas.Modules.Audit;

public sealed record AuditEventInfo(string Code, string Category, string Label);

/// <summary>
/// CATÁLOGO ÚNICO DE EVENTOS DE AUDITORÍA (ADR 0003 §7). <see cref="IAuditLog.Stage"/> rechaza un código que no esté aquí.
/// Obligatorio registrar: dinero (ventas, cobros, caja, finanzas), accesos (sesión, contraseñas, usuarios, roles y permisos) y datos
/// de clientes y pacientes. Para una operación nueva: declarar su evento aquí y llamar a <c>Stage</c> antes del SaveChanges.
/// </summary>
public static class AuditEvents
{
    public const string Money = "money";
    public const string Access = "access";
    public const string Customers = "customers";
    public const string Settings = "settings";

    // ---- Accesos ----
    public const string LoginSucceeded = "auth.login";
    public const string LoginFailed = "auth.login_failed";
    public const string Logout = "auth.logout";
    public const string BranchSelected = "auth.branch_selected";
    public const string PasswordChanged = "auth.password_changed";
    public const string PasswordResetRequested = "auth.password_reset_requested";
    public const string PasswordReset = "auth.password_reset";
    public const string UserCreated = "user.created";
    public const string UserEmailChanged = "user.email_changed";
    public const string UserEnabled = "user.enabled";
    public const string UserDisabled = "user.disabled";
    public const string UserDeleted = "user.deleted";
    public const string UserRolesChanged = "user.roles_changed";
    public const string RoleCreated = "role.created";
    public const string RoleUpdated = "role.updated";
    public const string RoleDeleted = "role.deleted";
    public const string SupportSessionStarted = "support.session_started";

    // ---- Dinero ----
    public const string SaleCreated = "sale.created";
    public const string SaleUpdated = "sale.updated";
    public const string SaleFinalized = "sale.finalized";
    public const string SaleVoided = "sale.voided";
    public const string SalePaymentAdded = "sale.payment_added";
    public const string SalePaymentUpdated = "sale.payment_updated";
    public const string SalePaymentDeleted = "sale.payment_deleted";
    public const string CashOpened = "cash.opened";
    public const string CashMovement = "cash.movement";
    public const string CashClosed = "cash.closed";
    public const string TreasuryAccountCreated = "treasury.account_created";
    public const string TreasuryAccountUpdated = "treasury.account_updated";
    public const string TreasuryAccountDeleted = "treasury.account_deleted";
    public const string TreasuryMovement = "treasury.movement";
    public const string ExpenseRegistered = "finance.expense";
    public const string TransferRegistered = "finance.transfer";
    public const string PayableCreated = "payable.created";
    public const string PayablePaid = "payable.payment";

    // ---- Clientes y pacientes ----
    public const string CustomerCreated = "customer.created";
    public const string CustomerUpdated = "customer.updated";
    public const string CustomerDeactivated = "customer.deactivated";
    public const string CustomerRestored = "customer.restored";
    public const string CustomerDeleted = "customer.deleted";
    public const string PatientCreated = "patient.created";
    public const string PatientUpdated = "patient.updated";
    public const string PatientDeactivated = "patient.deactivated";
    public const string PatientRestored = "patient.restored";
    public const string PatientDeleted = "patient.deleted";

    // ---- Configuración ----
    public const string BranchUpdated = "branch.updated";

    public static readonly IReadOnlyList<AuditEventInfo> All =
    [
        new(LoginSucceeded, Access, "Inicio de sesión"),
        new(LoginFailed, Access, "Intento de inicio de sesión fallido"),
        new(Logout, Access, "Cierre de sesión"),
        new(BranchSelected, Access, "Cambio de sucursal de la sesión"),
        new(PasswordChanged, Access, "Cambio de contraseña"),
        new(PasswordResetRequested, Access, "Pedido de recuperación de contraseña"),
        new(PasswordReset, Access, "Contraseña restablecida por enlace"),
        new(UserCreated, Access, "Usuario creado"),
        new(UserEmailChanged, Access, "Correo de acceso cambiado"),
        new(UserEnabled, Access, "Usuario activado"),
        new(UserDisabled, Access, "Usuario desactivado"),
        new(UserDeleted, Access, "Usuario eliminado"),
        new(UserRolesChanged, Access, "Roles de un usuario cambiados"),
        new(RoleCreated, Access, "Rol creado"),
        new(RoleUpdated, Access, "Rol o permisos modificados"),
        new(RoleDeleted, Access, "Rol eliminado"),
        new(SupportSessionStarted, Access, "Soporte ingresó a la clínica"),

        new(SaleCreated, Money, "Venta creada"),
        new(SaleUpdated, Money, "Venta modificada"),
        new(SaleFinalized, Money, "Venta finalizada"),
        new(SaleVoided, Money, "Venta anulada"),
        new(SalePaymentAdded, Money, "Cobro registrado"),
        new(SalePaymentUpdated, Money, "Cobro modificado"),
        new(SalePaymentDeleted, Money, "Cobro eliminado"),
        new(CashOpened, Money, "Apertura de caja"),
        new(CashMovement, Money, "Movimiento de caja"),
        new(CashClosed, Money, "Cierre de caja"),
        new(TreasuryAccountCreated, Money, "Cuenta de tesorería creada"),
        new(TreasuryAccountUpdated, Money, "Cuenta de tesorería modificada"),
        new(TreasuryAccountDeleted, Money, "Cuenta de tesorería eliminada"),
        new(TreasuryMovement, Money, "Movimiento de tesorería"),
        new(ExpenseRegistered, Money, "Egreso registrado"),
        new(TransferRegistered, Money, "Transferencia entre cuentas"),
        new(PayableCreated, Money, "Cuenta por pagar registrada"),
        new(PayablePaid, Money, "Pago de cuenta por pagar"),

        new(CustomerCreated, Customers, "Cliente creado"),
        new(CustomerUpdated, Customers, "Cliente modificado"),
        new(CustomerDeactivated, Customers, "Cliente desactivado"),
        new(CustomerRestored, Customers, "Cliente reactivado"),
        new(CustomerDeleted, Customers, "Cliente eliminado definitivamente"),
        new(PatientCreated, Customers, "Paciente creado"),
        new(PatientUpdated, Customers, "Paciente modificado"),
        new(PatientDeactivated, Customers, "Paciente desactivado"),
        new(PatientRestored, Customers, "Paciente reactivado"),
        new(PatientDeleted, Customers, "Paciente eliminado definitivamente"),

        new(BranchUpdated, Settings, "Sucursal modificada"),
    ];

    public static readonly IReadOnlyDictionary<string, string> CategoryLabels = new Dictionary<string, string>
    {
        [Money] = "Dinero",
        [Access] = "Accesos",
        [Customers] = "Clientes y pacientes",
        [Settings] = "Configuración",
    };

    private static readonly Dictionary<string, AuditEventInfo> ByCode = All.ToDictionary(e => e.Code);

    public static AuditEventInfo? Find(string code) => ByCode.GetValueOrDefault(code);
}
