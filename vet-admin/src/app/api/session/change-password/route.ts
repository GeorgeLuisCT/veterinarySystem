import { type NextRequest } from 'next/server'
import { REFRESH_COOKIE_NAME, SESSION_COOKIE_NAME } from '@/lib/session-cookie'
import { badInput, postPlatform, readJson, relay, unreachable } from '@/lib/bff'

/** Cambio de contraseña: agrega el refresh de la cookie para conservar esta sesión y cerrar las demás. */
export async function POST(req: NextRequest) {
  const body = await readJson(req)
  if (!body) return badInput()
  try {
    return relay(
      await postPlatform(
        req,
        'auth/change-password',
        {
          currentPassword: body.currentPassword,
          newPassword: body.newPassword,
          refreshToken: req.cookies.get(REFRESH_COOKIE_NAME)?.value,
        },
        req.cookies.get(SESSION_COOKIE_NAME)?.value
      )
    )
  } catch {
    return unreachable()
  }
}
