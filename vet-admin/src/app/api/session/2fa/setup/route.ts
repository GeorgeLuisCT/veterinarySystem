import { NextResponse, type NextRequest } from 'next/server'
import { SETUP_COOKIE_NAME, errorBody } from '@/lib/session-cookie'
import { postPlatform, relay, unreachable } from '@/lib/bff'

/** Genera la clave TOTP (QR) del superadmin que aún no configuró el 2FA obligatorio. */
export async function POST(req: NextRequest) {
  const setupToken = req.cookies.get(SETUP_COOKIE_NAME)?.value
  if (!setupToken) {
    return NextResponse.json(errorBody('TOKEN_INVALID', 'La configuración venció. Vuelve a iniciar sesión'), {
      status: 401,
    })
  }
  try {
    return relay(await postPlatform(req, 'auth/2fa/setup', { setupToken }))
  } catch {
    return unreachable()
  }
}
