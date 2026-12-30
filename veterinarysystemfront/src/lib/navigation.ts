"use client";

/**
 * Navegación consciente de la clínica. La app vive bajo `/<empresa>/...` (ver docs/adr/0002), pero el código sigue
 * escribiendo las rutas como siempre (`/dashboard/...`, `/login`): estos envoltorios agregan el prefijo al navegar y lo
 * quitan al leer la ruta actual. Úsalos en lugar de los de `next/navigation` (y `@/lib/tenant-link` en lugar de
 * `next/link`). En componentes de servidor, arma la ruta con `withTenant(path, empresa)` a partir de `params`.
 */
import { useMemo } from "react";
import {
  redirect as nextRedirect,
  useParams,
  usePathname as useNextPathname,
  useRouter as useNextRouter,
} from "next/navigation";
import { getTenant } from "@/services/tenant";

export { withTenant, stripTenant } from "@/services/tenant";
import { withTenant, stripTenant } from "@/services/tenant";

/** Empresa de la URL actual (`/<empresa>/...`). */
export function useTenant(): string | null {
  const params = useParams<{ empresa?: string }>();
  return params?.empresa ?? getTenant();
}

/** Igual que el de Next, pero las rutas absolutas se resuelven dentro de la clínica actual. */
export function useRouter() {
  const router = useNextRouter();
  const tenant = useTenant();
  return useMemo(
    () => ({
      ...router,
      push: (href: string, options?: Parameters<typeof router.push>[1]) => router.push(withTenant(href, tenant), options),
      replace: (href: string, options?: Parameters<typeof router.replace>[1]) =>
        router.replace(withTenant(href, tenant), options),
      prefetch: (href: string, options?: Parameters<typeof router.prefetch>[1]) =>
        router.prefetch(withTenant(href, tenant), options),
    }),
    [router, tenant]
  );
}

/** Ruta actual SIN el prefijo de la clínica: `/coryvet/dashboard/pos` → `/dashboard/pos`. */
export function usePathname(): string {
  const pathname = useNextPathname();
  const tenant = useTenant();
  return stripTenant(pathname ?? "/", tenant);
}

/** `redirect` para componentes de cliente: la clínica se toma de la URL actual. */
export function redirect(path: string): never {
  return nextRedirect(withTenant(path, getTenant()));
}
