import { getTenant, withTenant } from "@/services/tenant";

/**
 * Sesión desde el navegador (ADR 0003 §2). Los tokens viven en cookies HttpOnly que solo leen los route handlers de Next
 * (`/<clínica>/api/...`): aquí no hay tokens, solo llamadas a esas rutas del mismo origen.
 */
export function authUrl(action: string, tenant: string | null = getTenant()): string {
  return `/${tenant ?? ""}/api/auth/${action}`;
}

/** Cierra la sesión (revoca el refresh y borra las cookies) y vuelve al login de la clínica. */
export async function logout(redirect = true): Promise<void> {
  const tenant = getTenant();
  try {
    await fetch(authUrl("logout", tenant), { method: "POST" });
  } catch {
    // aunque falle la red, se vuelve al login
  }
  if (redirect && typeof window !== "undefined") window.location.href = withTenant("/login", tenant);
}
