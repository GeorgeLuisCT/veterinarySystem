import { NextRequest, NextResponse } from "next/server";
import { isSecureRequest, setSessionCookies } from "@/lib/auth/session";
import { badInput, notFound, postBackend, readJson, relay, tenantFromParams, unreachable } from "@/lib/auth/route-helpers";

/** Login: el backend emite access y refresh; aquí se guardan en cookies HttpOnly y al navegador solo le llegan las sucursales. */
export async function POST(request: NextRequest, context: { params: Promise<{ empresa: string }> }) {
  const tenant = await tenantFromParams(context.params);
  if (!tenant) return notFound();
  const body = await readJson(request);
  if (!body) return badInput();

  let backend: Response;
  try {
    backend = await postBackend("/auth/login", tenant, { email: body.email, password: body.password });
  } catch {
    return unreachable();
  }
  if (!backend.ok) return relay(backend);

  const data = await backend.json();
  const response = NextResponse.json({ branches: data.branches ?? [] });
  setSessionCookies(response, data, tenant, isSecureRequest(request));
  return response;
}
