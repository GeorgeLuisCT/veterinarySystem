import { NextRequest, NextResponse } from "next/server";
import { backendUrl, errorBody, isSecureRequest, readJwtPayload, setSupportSessionCookies } from "@/lib/auth/session";
import { badInput, notFound, readJson, tenantFromParams, unreachable } from "@/lib/auth/route-helpers";

/**
 * Sesión de soporte abierta desde el panel de superadmin (`/<clínica>/login#impersonate=<token>`): el token se comprueba
 * contra el backend y se guarda en la cookie HttpOnly. No hay refresh: dura lo que dura el token (30 min).
 */
export async function POST(request: NextRequest, context: { params: Promise<{ empresa: string }> }) {
  const tenant = await tenantFromParams(context.params);
  if (!tenant) return notFound();
  const body = await readJson(request);
  if (!body || typeof body.token !== "string") return badInput();
  const token = body.token.trim();
  const payload = readJwtPayload(token);
  if (!payload || typeof payload.impersonated_by !== "string") {
    return NextResponse.json(errorBody("TOKEN_INVALID", "El enlace de soporte no es válido"), { status: 401 });
  }

  let check: Response;
  try {
    check = await fetch(backendUrl("/auth/me"), {
      headers: { Authorization: `Bearer ${token}`, "X-Tenant": tenant },
      cache: "no-store",
    });
  } catch {
    return unreachable();
  }
  if (!check.ok) {
    return NextResponse.json(errorBody("TOKEN_INVALID", "El enlace de soporte venció o no es de esta clínica"), {
      status: 401,
    });
  }

  const exp = typeof payload.exp === "number" ? payload.exp : 0;
  const expiresIn = Math.max(60, exp - Math.floor(Date.now() / 1000));
  const response = NextResponse.json({ ok: true });
  setSupportSessionCookies(response, token, expiresIn, tenant, isSecureRequest(request));
  return response;
}
