import { NextRequest, NextResponse } from "next/server";
import {
  ACCESS_TOKEN_COOKIE,
  REFRESH_TOKEN_COOKIE,
  backendUrl,
  clearSessionCookies,
  errorBody,
  isSecureRequest,
  refreshSession,
  setSessionCookies,
  type IssuedTokens,
} from "@/lib/auth/session";
import { normalizeTenant } from "@/services/tenant";

/**
 * Proxy del mismo origen (ADR 0003 §2): el navegador llama a `/<clínica>/api/proxy/<ruta>` y aquí se agrega
 * `Authorization` (de la cookie HttpOnly) y `X-Tenant`. Si el backend responde 401 se renueva la sesión con el refresh
 * y se reintenta una vez; si tampoco se puede, se borran las cookies y el cliente vuelve al login.
 */
const FORWARDED_RESPONSE_HEADERS = ["content-type", "content-disposition", "retry-after", "cache-control"];

async function forward(request: NextRequest, path: string[], tenant: string, accessToken: string | undefined, body?: ArrayBuffer) {
  const headers: Record<string, string> = { "X-Tenant": tenant };
  const contentType = request.headers.get("content-type");
  if (contentType) headers["Content-Type"] = contentType;
  const accept = request.headers.get("accept");
  if (accept) headers.Accept = accept;
  const forwardedFor = request.headers.get("x-forwarded-for");
  if (forwardedFor) headers["X-Forwarded-For"] = forwardedFor;
  if (accessToken) headers.Authorization = `Bearer ${accessToken}`;
  return fetch(backendUrl(`/${path.map(encodeURIComponent).join("/")}${request.nextUrl.search}`), {
    method: request.method,
    headers,
    body,
    cache: "no-store",
    redirect: "manual",
  });
}

async function handle(request: NextRequest, context: { params: Promise<{ empresa: string; path: string[] }> }) {
  const { empresa, path } = await context.params;
  const tenant = normalizeTenant(empresa);
  // Lo de plataforma no se expone en el host de la app (ADR 0002).
  if (!tenant || tenant !== empresa || path[0] === "platform") {
    return NextResponse.json(errorBody("NOT_FOUND", "Recurso no encontrado"), { status: 404 });
  }

  const secure = isSecureRequest(request);
  const hasBody = request.method !== "GET" && request.method !== "HEAD";
  const body = hasBody ? await request.arrayBuffer() : undefined;
  let backend: Response;
  let refreshed: IssuedTokens | null = null;
  let sessionLost = false;
  try {
    backend = await forward(request, path, tenant, request.cookies.get(ACCESS_TOKEN_COOKIE)?.value, body);
    // Las rutas de autenticación sin sesión (forgot/reset) no disparan renovación.
    if (backend.status === 401 && path[0] !== "auth") {
      const refreshToken = request.cookies.get(REFRESH_TOKEN_COOKIE)?.value;
      refreshed = await refreshSession(refreshToken, tenant);
      if (refreshed) backend = await forward(request, path, tenant, refreshed.accessToken, body);
      else sessionLost = Boolean(refreshToken || request.cookies.get(ACCESS_TOKEN_COOKIE));
    }
  } catch {
    return NextResponse.json(errorBody("INTERNAL_ERROR", "No se pudo conectar con el servidor. Intenta de nuevo"), {
      status: 502,
    });
  }

  const headers = new Headers();
  for (const name of FORWARDED_RESPONSE_HEADERS) {
    const value = backend.headers.get(name);
    if (value) headers.set(name, value);
  }
  const payload = backend.status === 204 || backend.status === 304 ? null : await backend.arrayBuffer();
  const response = new NextResponse(payload, { status: backend.status, headers });

  let tenantMismatch = false;
  if (backend.status === 403 && (backend.headers.get("content-type") ?? "").includes("application/json") && payload) {
    try {
      tenantMismatch = JSON.parse(new TextDecoder().decode(payload))?.code === "TENANT_MISMATCH";
    } catch {
      tenantMismatch = false;
    }
  }

  if (sessionLost || tenantMismatch || (refreshed === null && backend.status === 401 && path[0] !== "auth")) {
    clearSessionCookies(response, tenant, secure);
  } else if (refreshed) {
    setSessionCookies(response, refreshed, tenant, secure);
  }
  return response;
}

export { handle as GET, handle as POST, handle as PUT, handle as PATCH, handle as DELETE };
