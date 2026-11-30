import { NextRequest, NextResponse } from "next/server";

/**
 * - `/<empresa>/dashboard/**` sin sesión → `/<empresa>/login`. La cookie del token va limitada a `/<empresa>`, así que
 *   una sesión de otra clínica nunca llega aquí.
 * - Rutas antiguas sin empresa (`/dashboard/**`, `/login`) → `/`, donde se elige la clínica.
 */
export function middleware(req: NextRequest) {
  const [first, second] = req.nextUrl.pathname.split("/").filter(Boolean);

  if (first === "dashboard" || first === "login") {
    return NextResponse.redirect(new URL("/", req.url));
  }

  if (second === "dashboard" && !req.cookies.get("token")?.value) {
    return NextResponse.redirect(new URL(`/${first}/login`, req.url));
  }

  return NextResponse.next();
}

export const config = {
  matcher: ["/dashboard/:path*", "/login", "/:empresa/dashboard/:path*"],
};
