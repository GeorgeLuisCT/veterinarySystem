import { NextResponse, type NextRequest } from 'next/server'
import { setSessionCookies, setSetupCookie } from '@/lib/session-cookie'
import { badInput, postPlatform, readJson, relay, unreachable } from '@/lib/bff'

/**
 * Login del superadmin: correo + contraseña + código TOTP. Si el 2FA aún no está configurado, el backend no abre sesión y
 * entrega un token corto de configuración, que se guarda en cookie HttpOnly para los pasos /api/session/2fa/*.
 */
export async function POST(req: NextRequest) {
  const body = await readJson(req)
  if (!body) return badInput()

  let upstream: Response
  try {
    upstream = await postPlatform(req, 'auth/login', { email: body.email, password: body.password, code: body.code })
  } catch {
    return unreachable()
  }
  if (!upstream.ok) return relay(upstream)

  const data = await upstream.json()
  if (data.twoFactorSetupRequired && typeof data.setupToken === 'string') {
    const res = NextResponse.json({ twoFactorSetupRequired: true })
    setSetupCookie(res, req, data.setupToken)
    return res
  }
  const res = NextResponse.json({ twoFactorSetupRequired: false, admin: data.admin })
  setSessionCookies(res, req, data)
  return res
}
