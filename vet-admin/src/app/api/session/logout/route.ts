import { NextResponse, type NextRequest } from 'next/server'
import { REFRESH_COOKIE_NAME, clearSessionCookie } from '@/lib/session-cookie'
import { postPlatform } from '@/lib/bff'

/** Revoca el refresh en el backend y borra las cookies. */
export async function POST(req: NextRequest) {
  const refreshToken = req.cookies.get(REFRESH_COOKIE_NAME)?.value
  if (refreshToken) {
    try {
      await postPlatform(req, 'auth/logout', { refreshToken })
    } catch {
      // aunque el backend no responda, la sesión del navegador termina
    }
  }
  const res = NextResponse.json({ ok: true })
  clearSessionCookie(res, req)
  return res
}
