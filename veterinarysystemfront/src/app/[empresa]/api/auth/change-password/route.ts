import { NextRequest } from "next/server";
import { ACCESS_TOKEN_COOKIE, REFRESH_TOKEN_COOKIE } from "@/lib/auth/session";
import { badInput, notFound, postBackend, readJson, relay, tenantFromParams, unreachable } from "@/lib/auth/route-helpers";

/** Cambio de contraseña: agrega el refresh de la cookie para que el backend conserve esta sesión y cierre las demás. */
export async function POST(request: NextRequest, context: { params: Promise<{ empresa: string }> }) {
  const tenant = await tenantFromParams(context.params);
  if (!tenant) return notFound();
  const body = await readJson(request);
  if (!body) return badInput();
  try {
    return relay(
      await postBackend(
        "/auth/change-password",
        tenant,
        {
          currentPassword: body.currentPassword,
          newPassword: body.newPassword,
          refreshToken: request.cookies.get(REFRESH_TOKEN_COOKIE)?.value,
        },
        request.cookies.get(ACCESS_TOKEN_COOKIE)?.value
      )
    );
  } catch {
    return unreachable();
  }
}
