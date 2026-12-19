import { NextRequest, NextResponse } from "next/server";
import {
  REFRESH_TOKEN_COOKIE,
  clearSessionCookies,
  errorBody,
  isSecureRequest,
  refreshSession,
  setSessionCookies,
} from "@/lib/auth/session";
import { notFound, tenantFromParams } from "@/lib/auth/route-helpers";

/** Renueva la sesión con el refresh de la cookie (rotativo). Si falla, borra las cookies: hay que volver a entrar. */
export async function POST(request: NextRequest, context: { params: Promise<{ empresa: string }> }) {
  const tenant = await tenantFromParams(context.params);
  if (!tenant) return notFound();
  const secure = isSecureRequest(request);
  const tokens = await refreshSession(request.cookies.get(REFRESH_TOKEN_COOKIE)?.value, tenant);
  if (!tokens) {
    const response = NextResponse.json(errorBody("TOKEN_INVALID", "La sesión venció. Vuelve a iniciar sesión"), {
      status: 401,
    });
    clearSessionCookies(response, tenant, secure);
    return response;
  }
  const response = NextResponse.json({ expiresIn: tokens.expiresIn });
  setSessionCookies(response, tokens, tenant, secure);
  return response;
}
