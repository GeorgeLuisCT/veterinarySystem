import { NextResponse } from "next/server";

/**
 * Sesión del navegador (ADR 0003 §2): el access token y el refresh token viven en cookies `HttpOnly`, `Secure` en https,
 * `SameSite=Lax` y `Path=/<clínica>` (ADR 0002). Solo los route handlers de Next (`app/[empresa]/api/...`) y el
 * middleware los leen; el JavaScript del navegador nunca los ve. Este módulo es solo de servidor.
 */
export const ACCESS_TOKEN_COOKIE = "vet_at";
export const REFRESH_TOKEN_COOKIE = "vet_rt";
/** Marca del refresh en una sesión de soporte (impersonación): no hay refresh real, la sesión dura lo que dura el token. */
export const SUPPORT_SESSION_MARKER = "support";

const REFRESH_TOKEN_MAX_AGE_SECONDS = 60 * 60 * 24 * 30;

export interface IssuedTokens {
  accessToken: string;
  refreshToken: string;
  expiresIn: number;
}

/** URL del backend para llamadas desde el servidor de Next (red interna en Docker). Nunca la usa el navegador. */
export function backendUrl(path: string): string {
  const configured =
    process.env.INTERNAL_API_URL ?? process.env.API_PROXY_URL ?? process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:8085/api";
  const root = configured.replace(/\/+$/, "").replace(/\/api$/, "");
  return `${root}/api${path.startsWith("/") ? path : `/${path}`}`;
}

/** Secure solo si la petición llegó por https (detrás de nginx/Cloudflare lo dice X-Forwarded-Proto). */
export function isSecureRequest(request: { headers: Headers; nextUrl?: URL }): boolean {
  const forwarded = request.headers.get("x-forwarded-proto");
  if (forwarded) return forwarded.split(",")[0].trim() === "https";
  return request.nextUrl?.protocol === "https:";
}

function cookieOptions(maxAgeSeconds: number, tenant: string, secure: boolean) {
  return {
    httpOnly: true,
    secure,
    sameSite: "lax" as const,
    path: `/${tenant}`,
    maxAge: maxAgeSeconds,
  };
}

export function setSessionCookies(response: NextResponse, tokens: IssuedTokens, tenant: string, secure: boolean): void {
  response.cookies.set(ACCESS_TOKEN_COOKIE, tokens.accessToken, cookieOptions(tokens.expiresIn, tenant, secure));
  response.cookies.set(REFRESH_TOKEN_COOKIE, tokens.refreshToken, cookieOptions(REFRESH_TOKEN_MAX_AGE_SECONDS, tenant, secure));
}

export function setSupportSessionCookies(
  response: NextResponse,
  accessToken: string,
  expiresIn: number,
  tenant: string,
  secure: boolean
): void {
  response.cookies.set(ACCESS_TOKEN_COOKIE, accessToken, cookieOptions(expiresIn, tenant, secure));
  response.cookies.set(REFRESH_TOKEN_COOKIE, SUPPORT_SESSION_MARKER, cookieOptions(expiresIn, tenant, secure));
}

export function clearSessionCookies(response: NextResponse, tenant: string, secure: boolean): void {
  response.cookies.set(ACCESS_TOKEN_COOKIE, "", cookieOptions(0, tenant, secure));
  response.cookies.set(REFRESH_TOKEN_COOKIE, "", cookieOptions(0, tenant, secure));
}

/**
 * Renueva la sesión con el refresh token. El backend lo rota y trata un segundo uso como robo (revoca la familia), así
 * que las peticiones simultáneas con el mismo refresh comparten una sola renovación: el resultado se recuerda unos
 * segundos por token (en esta instancia de Next).
 */
const inflight = new Map<string, { at: number; result: Promise<IssuedTokens | null> }>();
const SHARE_MS = 10_000;

export function refreshSession(refreshToken: string | undefined, tenant: string): Promise<IssuedTokens | null> {
  if (!refreshToken || refreshToken === SUPPORT_SESSION_MARKER) return Promise.resolve(null);
  const now = Date.now();
  for (const [key, entry] of inflight) if (now - entry.at > SHARE_MS) inflight.delete(key);
  const existing = inflight.get(refreshToken);
  if (existing) return existing.result;

  const result = (async () => {
    try {
      const response = await fetch(backendUrl("/auth/refresh"), {
        method: "POST",
        headers: { "Content-Type": "application/json", "X-Tenant": tenant },
        body: JSON.stringify({ refreshToken }),
        cache: "no-store",
      });
      if (!response.ok) return null;
      const data = await response.json();
      return { accessToken: data.accessToken, refreshToken: data.refreshToken, expiresIn: data.expiresIn } as IssuedTokens;
    } catch {
      return null;
    }
  })();
  inflight.set(refreshToken, { at: now, result });
  return result;
}

/** Cuerpo de error con el formato único de la API (ADR 0003 §4), para respuestas que arma el propio BFF. */
export function errorBody(code: string, message: string) {
  return { code, message, errors: null, traceId: crypto.randomUUID() };
}

/** Lee el payload de un JWT sin validar la firma (solo para mostrar datos; quien valida es el backend). */
export function readJwtPayload(token: string | undefined): Record<string, unknown> | null {
  if (!token) return null;
  const parts = token.split(".");
  if (parts.length !== 3) return null;
  try {
    const base64 = parts[1].replace(/-/g, "+").replace(/_/g, "/");
    const padded = base64.padEnd(base64.length + ((4 - (base64.length % 4)) % 4), "=");
    const bytes = Uint8Array.from(atob(padded), (c) => c.charCodeAt(0));
    return JSON.parse(new TextDecoder().decode(bytes));
  } catch {
    return null;
  }
}
