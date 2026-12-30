/**
 * Empresa (clínica) con la que trabaja el navegador. Es el primer segmento de la ruta: `vet-app.gaedet.com/coryvet/...`
 * (en local, `localhost:3100/coryvet/...`). Nunca la escribe el usuario. Ver docs/adr/0002-urls-por-producto-y-empresa.md.
 *
 * Sin sesión (login y portal público) se envía al backend en la cabecera X-Tenant; con sesión manda la del JWT, y el
 * backend rechaza (403) si ambas no coinciden.
 */
const SLUG = /^[a-z][a-z0-9-]{1,38}[a-z0-9]$/;

/** Primeros segmentos que nunca son una empresa (la misma lista la valida el backend al crear empresas). */
export const RESERVED_SLUGS = new Set([
  "api", "app", "admin", "login", "logout", "registro", "signup", "dashboard", "landing", "static", "public",
  "assets", "images", "favicon", "robots", "sitemap", "www", "demo", "soporte", "help", "status",
]);

export function normalizeTenant(value: string | null | undefined): string | null {
  const v = value?.trim().toLowerCase();
  return v && SLUG.test(v) && !RESERVED_SLUGS.has(v) ? v : null;
}

/** Empresa a partir de una ruta: `/coryvet/dashboard` → `coryvet`. */
export function tenantFromPath(pathname: string | null | undefined): string | null {
  const first = pathname?.split("/").filter(Boolean)[0];
  return normalizeTenant(first);
}

/** Para código de cliente fuera de React (axios, utilidades): lee `window.location`. */
export function getTenant(): string | null {
  if (typeof window === "undefined") return null;
  return tenantFromPath(window.location.pathname);
}

/** Antepone la empresa a una ruta absoluta de la app: `/dashboard` → `/coryvet/dashboard`. Respeta URLs externas. */
export function withTenant(path: string, tenant: string | null | undefined): string {
  if (!tenant || !path.startsWith("/") || path.startsWith("//")) return path;
  if (path === `/${tenant}` || path.startsWith(`/${tenant}/`) || path.startsWith(`/${tenant}?`)) return path;
  return path === "/" ? `/${tenant}` : `/${tenant}${path}`;
}

/** Quita la empresa de una ruta: `/coryvet/dashboard` → `/dashboard`. */
export function stripTenant(pathname: string, tenant: string | null | undefined): string {
  if (!tenant) return pathname;
  if (pathname === `/${tenant}`) return "/";
  return pathname.startsWith(`/${tenant}/`) ? pathname.slice(tenant.length + 1) : pathname;
}
