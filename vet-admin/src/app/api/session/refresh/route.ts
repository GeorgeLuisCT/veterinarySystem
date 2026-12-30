import { NextResponse, type NextRequest } from 'next/server'
import { REFRESH_COOKIE_NAME, clearSessionCookie, errorBody, refreshSession, setSessionCookies } from '@/lib/session-cookie'

/** Renueva la sesión con el refresh de la cookie. Si no se puede, borra las cookies. */
export async function POST(req: NextRequest) {
  const tokens = await refreshSession(req.cookies.get(REFRESH_COOKIE_NAME)?.value)
  if (!tokens) {
    const res = NextResponse.json(errorBody('TOKEN_INVALID', 'La sesión venció. Vuelve a iniciar sesión'), {
      status: 401,
    })
    clearSessionCookie(res, req)
    return res
  }
  const res = NextResponse.json({ expiresIn: tokens.expiresIn })
  setSessionCookies(res, req, tokens)
  return res
}
