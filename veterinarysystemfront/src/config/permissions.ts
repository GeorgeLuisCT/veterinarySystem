import { useUser } from "@/context/user-context";

/**
 * Códigos de permiso del backend (`Permissions.cs`, ADR 0003 §6). La pantalla oculta lo que el usuario no puede hacer;
 * quien decide de verdad es la API (403 si no tiene el permiso).
 */
export const PERM = {
  appointmentsView: "appointments.view",
  appointmentsManage: "appointments.manage",
  remindersManage: "reminders.manage",
  customersView: "customers.view",
  customersManage: "customers.manage",
  patientsManage: "patients.manage",
  customersDelete: "customers.delete",
  clinicalAttend: "clinical.attend",
  clinicalHistory: "clinical.history",
  clinicalCatalogs: "clinical.catalogs",
  hospitalizationManage: "hospitalization.manage",
  surgeryOrders: "surgery.orders",
  surgeryManage: "surgery.manage",
  laboratoryManage: "laboratory.manage",
  groomingManage: "grooming.manage",
  fieldworkManage: "fieldwork.manage",
  salesView: "sales.view",
  salesManage: "sales.manage",
  salesVoid: "sales.void",
  cashView: "cash.view",
  cashOperate: "cash.operate",
  cashHistory: "cash.history",
  treasuryView: "treasury.view",
  financeManage: "finance.manage",
  inventoryView: "inventory.view",
  inventoryManage: "inventory.manage",
  inventoryDelete: "inventory.delete",
  reportsView: "reports.view",
  employeesView: "employees.view",
  employeesManage: "employees.manage",
  usersManage: "users.manage",
  rolesManage: "roles.manage",
  branchesManage: "branches.manage",
  settingsCompany: "settings.company",
  settingsBranch: "settings.branch",
  settingsCatalogs: "settings.catalogs",
  billingManage: "billing.manage",
  auditView: "audit.view",
} as const;

/** Lista de permisos exigidos (alguno basta) para un ítem de menú o tarjeta; vacía = cualquiera con sesión. */
export const need = (...required: string[]): string[] => required;

/** ¿Tiene alguno de los permisos? Lista vacía = basta con haber iniciado sesión. */
export const hasAny = (granted: readonly string[] | undefined, required: readonly string[]) =>
  required.length === 0 || required.some((p) => (granted ?? []).includes(p));

/** Permisos efectivos del usuario (vienen de /api/auth/me) y un atajo para preguntar por ellos. */
export function usePermissions() {
  const { userInfo } = useUser();
  const granted = userInfo?.permissions ?? [];
  return {
    permissions: granted,
    can: (...required: string[]) => hasAny(granted, required),
  };
}
