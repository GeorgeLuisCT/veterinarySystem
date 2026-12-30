import { NextResponse, type NextRequest } from 'next/server'
import { SETUP_COOKIE_NAME, errorBody, setSessionCookies } from '@/lib/session-cookie'
import { badInput, postPlatform, readJson, relay, unreachable } from '@/lib/bff'

/** Confirma el primer código TOTP: activa el 2FA y abre la sesión. */
export async function POST(req: NextRequest) {
  const setupToken = req.cookies.get(SETUP_COOKIE_NAME)?.value
  if (!setupToken) {
    return NextResponse.json(errorBody('TOKEN_INVALID', 'La configuración venció. Vuelve a iniciar sesión'), {
      status: 401,
    })
  }
  const body = await readJson(req)
  if (!body) return badInput()
  let upstream: Response
  try {
    upstream = await postPlatform(req, 'auth/2fa/activate', { setupToken, code: body.code })
  } catch {
    return unreachable()
  }
  if (!upstream.ok) return relay(upstream)
  const data = await upstream.json()
  const res = NextResponse.json({ admin: data.admin })
  setSessionCookies(res, req, data)
  return res
}
