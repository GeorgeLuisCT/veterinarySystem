import { NextRequest, NextResponse } from "next/server";
import { normalizeTenant } from "@/services/tenant";
import { backendUrl, errorBody } from "./session";

/** Clínica de la ruta del BFF (`/<clínica>/api/...`); null si no es válida o es un nombre reservado. */
export async function tenantFromParams(params: Promise<{ empresa: string }>): Promise<string | null> {
  const { empresa } = await params;
  const tenant = normalizeTenant(empresa);
  return tenant && tenant === empresa ? tenant : null;
}

export function notFound(): NextResponse {
  return NextResponse.json(errorBody("NOT_FOUND", "Recurso no encontrado"), { status: 404 });
}

/** Lee el cuerpo JSON del navegador; null si no es JSON válido. */
export async function readJson(request: NextRequest): Promise<Record<string, unknown> | null> {
  try {
    const body = await request.json();
    return body && typeof body === "object" ? (body as Record<string, unknown>) : null;
  } catch {
    return null;
  }
}

export function badInput(): NextResponse {
  return NextResponse.json(errorBody("BAD_INPUT", "El cuerpo de la solicitud no es un JSON válido"), { status: 400 });
}

/** POST al backend con la clínica en X-Tenant (y el access token si se da). */
export async function postBackend(path: string, tenant: string, body: unknown, accessToken?: string): Promise<Response> {
  const headers: Record<string, string> = { "Content-Type": "application/json", "X-Tenant": tenant };
  if (accessToken) headers.Authorization = `Bearer ${accessToken}`;
  return fetch(backendUrl(path), { method: "POST", headers, body: JSON.stringify(body), cache: "no-store" });
}

/** Respuesta del backend tal cual (JSON) cuando no hay cookies que tocar. */
export async function relay(response: Response): Promise<NextResponse> {
  const text = await response.text();
  if (!text) return new NextResponse(null, { status: response.status });
  try {
    return NextResponse.json(JSON.parse(text), { status: response.status });
  } catch {
    return NextResponse.json(errorBody("INTERNAL_ERROR", "Respuesta inesperada del servidor"), { status: 502 });
  }
}

export function unreachable(): NextResponse {
  return NextResponse.json(errorBody("INTERNAL_ERROR", "No se pudo conectar con el servidor. Intenta de nuevo"), {
    status: 502,
  });
}
