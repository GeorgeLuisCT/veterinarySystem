import { NextRequest, NextResponse } from "next/server";
import { REFRESH_TOKEN_COOKIE, SUPPORT_SESSION_MARKER, clearSessionCookies, isSecureRequest } from "@/lib/auth/session";
import { notFound, postBackend, tenantFromParams } from "@/lib/auth/route-helpers";

/** Cierra la sesión: revoca el refresh en el backend y borra las cookies de esta clínica. */
export async function POST(request: NextRequest, context: { params: Promise<{ empresa: string }> }) {
  const tenant = await tenantFromParams(context.params);
  if (!tenant) return notFound();
  const refreshToken = request.cookies.get(REFRESH_TOKEN_COOKIE)?.value;
  if (refreshToken && refreshToken !== SUPPORT_SESSION_MARKER) {
    try {
      await postBackend("/auth/logout", tenant, { refreshToken });
    } catch {
      // Sin backend igual se borran las cookies: la sesión del navegador termina.
    }
  }
  const response = NextResponse.json({ message: "Sesión cerrada" });
  clearSessionCookies(response, tenant, isSecureRequest(request));
  return response;
}
