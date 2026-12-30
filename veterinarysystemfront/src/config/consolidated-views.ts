/**
 * Pantallas cuyo backend admite la vista «Todas las sucursales» (ADR 0003, fase 4). En ellas la sucursal es un filtro opcional del
 * listado: sin sucursal responde con todas (`Ids.Has(branchId)` en el servicio). En el resto la sucursal es obligatoria (vender, abrir
 * caja, agendar, limpiar…), así que ahí la opción no se ofrece.
 *
 * Para admitir una pantalla nueva: el endpoint de su listado debe aceptar «sin sucursal», y se agrega aquí su ruta (sin
 * `/<clínica>`). No se agregan vistas consolidadas nuevas por este medio: solo se declaran las que el backend ya tenía.
 */
export const ALL_BRANCHES_ROUTES = [
  "/dashboard/pos/sales/history", // SaleService.ListAsync
  "/dashboard/cashbox/history", // CashSessionService.HistoryAsync
  "/dashboard/staff", // EmployeeService (lista y filtro por sucursal)
  "/dashboard/settings/staff",
  "/dashboard/inventory/products", // ProductService (existencias por sucursal)
  "/dashboard/inventory/movements/kardex", // InventoryServices (kardex)
  "/dashboard/clinical/laboratory", // LabGroomingServices (laboratorios)
  "/dashboard/reports", // ReportFilters.BranchIds
] as const;

/** ¿La ruta (sin el prefijo de la clínica) admite «Todas las sucursales»? */
export function supportsAllBranches(pathname: string | null | undefined): boolean {
  if (!pathname) return false;
  const path = pathname.split("?")[0].replace(/\/+$/, "");
  return ALL_BRANCHES_ROUTES.some((route) => path === route || path.startsWith(`${route}/`));
}

/**
 * ¿Se ofrece la opción? Solo a quien puede verla por permiso, tiene acceso a más de una sucursal y está en una pantalla que la
 * admite (el backend responde 403 a quien tiene una sola).
 */
export function canOfferAllBranches(opts: { allowedByPermission: boolean; branchCount: number; pathname: string | null | undefined }): boolean {
  return opts.allowedByPermission && opts.branchCount > 1 && supportsAllBranches(opts.pathname);
}
