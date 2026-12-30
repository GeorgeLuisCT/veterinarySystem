import { NextRequest, NextResponse } from "next/server";
import { ACCESS_TOKEN_COOKIE, REFRESH_TOKEN_COOKIE, isSecureRequest, setSessionCookies } from "@/lib/auth/session";
import { badInput, notFound, postBackend, readJson, relay, tenantFromParams, unreachable } from "@/lib/auth/route-helpers";

/** Elige la sucursal de la sesión: el backend rota el refresh y emite un access token con la sucursal. */
export async function POST(request: NextRequest, context: { params: Promise<{ empresa: string }> }) {
  const tenant = await tenantFromParams(context.params);
  if (!tenant) return notFound();
  const body = await readJson(request);
  if (!body) return badInput();

  let backend: Response;
  try {
    backend = await postBackend(
      "/auth/select-branch",
      tenant,
      { branchId: body.branchId, refreshToken: request.cookies.get(REFRESH_TOKEN_COOKIE)?.value },
      request.cookies.get(ACCESS_TOKEN_COOKIE)?.value
    );
  } catch {
    return unreachable();
  }
  if (!backend.ok) return relay(backend);

  const data = await backend.json();
  const response = NextResponse.json({ ok: true });
  setSessionCookies(response, data, tenant, isSecureRequest(request));
  return response;
}
