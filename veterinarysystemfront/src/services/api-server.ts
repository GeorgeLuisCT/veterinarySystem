import { cookies } from "next/headers";
import { ACCESS_TOKEN_COOKIE, backendUrl, readJwtPayload } from "@/lib/auth/session";
import { NIL_UUID } from "@/lib/ids";

/** Datos del usuario de la sesión, desde el servidor de Next: el access token sale de la cookie HttpOnly. */
export async function getUserInfo(tenant: string) {
  const token = (await cookies()).get(ACCESS_TOKEN_COOKIE)?.value;
  if (!token) {
    throw new Error("Unauthorized: No token found");
  }

  const res = await fetch(backendUrl("/auth/me"), {
    method: "GET",
    headers: {
      "Content-Type": "application/json",
      Authorization: `Bearer ${token}`,
      "X-Tenant": tenant,
    },
    cache: "no-store",
  });

  if (!res.ok) {
    throw new Error(`Failed to fetch user info: ${res.status}`);
  }

  const info = await res.json();
  // «Todas las sucursales» llega con el UUID nulo; en la app se representa con "" (falsy, como el 0 de antes).
  if (info?.selectedBranch?.id === NIL_UUID) info.selectedBranch.id = "";
  return info;
}

/** Correo del superadmin si la sesión es de soporte (claim `impersonated_by` del token de la cookie). */
export async function getImpersonatedBy(): Promise<string | null> {
  const token = (await cookies()).get(ACCESS_TOKEN_COOKIE)?.value;
  if (!token) return null;
  const value = readJwtPayload(token)?.impersonated_by;
  return typeof value === "string" && value.trim() ? value : null;
}
