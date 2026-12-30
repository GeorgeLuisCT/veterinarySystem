import { NextRequest, NextResponse } from "next/server";
import {
  ACCESS_TOKEN_COOKIE,
  REFRESH_TOKEN_COOKIE,
  clearSessionCookies,
  isSecureRequest,
  refreshSession,
  setSessionCookies,
} from "@/lib/auth/session";

/**
 * - `/<empresa>/dashboard/**` sin sesión → `/<empresa>/login`. Las cookies de sesión (HttpOnly) van limitadas a
 *   `/<empresa>`, así que una sesión de otra clínica nunca llega aquí.
 * - Si el access token ya venció pero hay refresh, se renueva aquí mismo (rotativo) antes de que el layout del servidor
 *   pida los datos del usuario, y se pasan las cookies nuevas tanto a la respuesta como a la petición en curso.
 * - Rutas antiguas sin empresa (`/dashboard/**`, `/login`) → `/`, donde se elige la clínica.
 */
export async function middleware(req: NextRequest) {
  const [first, second] = req.nextUrl.pathname.split("/").filter(Boolean);

  if (first === "dashboard" || first === "login") {
    return NextResponse.redirect(new URL("/", req.url));
  }
  if (second !== "dashboard") return NextResponse.next();

  const secure = isSecureRequest(req);
  if (req.cookies.get(ACCESS_TOKEN_COOKIE)?.value) return NextResponse.next();

  const tokens = await refreshSession(req.cookies.get(REFRESH_TOKEN_COOKIE)?.value, first);
  if (!tokens) {
    const redirect = NextResponse.redirect(new URL(`/${first}/login`, req.url));
    clearSessionCookies(redirect, first, secure);
    return redirect;
  }

  req.cookies.set(ACCESS_TOKEN_COOKIE, tokens.accessToken);
  req.cookies.set(REFRESH_TOKEN_COOKIE, tokens.refreshToken);
  const response = NextResponse.next({ request: { headers: req.headers } });
  setSessionCookies(response, tokens, first, secure);
  return response;
}

export const config = {
  matcher: ["/dashboard/:path*", "/login", "/:empresa/dashboard/:path*"],
};
