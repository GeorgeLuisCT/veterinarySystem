import type { NextRequest, NextResponse } from 'next/server'

/**
 * Sesión del panel de superadmin (ADR 0003 §2): access token (15 min) y refresh token rotativo (30 días) en cookies
 * HttpOnly, Secure en https, SameSite=Lax. El JavaScript del navegador nunca los ve; solo los leen los route handlers de
 * `/api/session/*`, el proxy `/api/platform/*` y el middleware. Mientras se configura el 2FA obligatorio, el token corto
 * de configuración también vive en una cookie HttpOnly.
 */
export const SESSION_COOKIE_NAME = 'vet_admin_at'
export const REFRESH_COOKIE_NAME = 'vet_admin_rt'
export const SETUP_COOKIE_NAME = 'vet_admin_2fa_setup'
const REFRESH_MAX_AGE_SECONDS = 60 * 60 * 24 * 30
const SETUP_MAX_AGE_SECONDS = 60 * 10

export interface IssuedTokens {
  accessToken: string
  refreshToken: string
  expiresIn: number
}

export function getApiProxyUrl(): string {
  return (process.env.API_PROXY_URL || 'http://localhost:8085').replace(/\/$/, '').replace(/\/api$/, '')
}

export function isSecureRequest(req: NextRequest): boolean {
  const proto = req.headers.get('x-forwarded-proto')
  if (proto) return proto.split(',')[0].trim() === 'https'
  return req.nextUrl.protocol === 'https:'
}

export interface JwtPayloadClaims {
  sub?: string
  adminId?: string
  is_superadmin?: string
  platform_role?: string
  exp?: number
  nbf?: number
}

export function decodeJwtPayload(token: string): JwtPayloadClaims | null {
  try {
    const parts = token.split('.')
    if (parts.length !== 3) return null
    const base64 = parts[1].replace(/-/g, '+').replace(/_/g, '/')
    const padded = base64.padEnd(base64.length + ((4 - (base64.length % 4)) % 4), '=')
    return JSON.parse(atob(padded)) as JwtPayloadClaims
  } catch {
    return null
  }
}

/** Solo para decidir redirecciones: quien valida de verdad la firma es el backend. */
export function isTokenActive(token: string | undefined): boolean {
  if (!token) return false
  const payload = decodeJwtPayload(token)
  if (!payload || payload.is_superadmin !== 'true') return false
  if (typeof payload.exp === 'number' && payload.exp * 1000 <= Date.now()) return false
  return true
}

function options(req: NextRequest, maxAge: number) {
  return { httpOnly: true, sameSite: 'lax' as const, secure: isSecureRequest(req), path: '/', maxAge }
}

export function setSessionCookies(res: NextResponse, req: NextRequest, tokens: IssuedTokens): void {
  res.cookies.set(SESSION_COOKIE_NAME, tokens.accessToken, options(req, tokens.expiresIn))
  res.cookies.set(REFRESH_COOKIE_NAME, tokens.refreshToken, options(req, REFRESH_MAX_AGE_SECONDS))
  res.cookies.set(SETUP_COOKIE_NAME, '', options(req, 0))
}

export function clearSessionCookie(res: NextResponse, req: NextRequest): void {
  res.cookies.set(SESSION_COOKIE_NAME, '', options(req, 0))
  res.cookies.set(REFRESH_COOKIE_NAME, '', options(req, 0))
  res.cookies.set(SETUP_COOKIE_NAME, '', options(req, 0))
}

export function setSetupCookie(res: NextResponse, req: NextRequest, setupToken: string): void {
  res.cookies.set(SETUP_COOKIE_NAME, setupToken, options(req, SETUP_MAX_AGE_SECONDS))
}

/**
 * Renueva con el refresh (rotativo). El backend trata un segundo uso del mismo refresh como robo y cierra la sesión, así
 * que las peticiones simultáneas comparten una sola renovación durante unos segundos.
 */
const inflight = new Map<string, { at: number; result: Promise<IssuedTokens | null> }>()
const SHARE_MS = 10_000

export function refreshSession(refreshToken: string | undefined): Promise<IssuedTokens | null> {
  if (!refreshToken) return Promise.resolve(null)
  const now = Date.now()
  for (const [key, entry] of inflight) if (now - entry.at > SHARE_MS) inflight.delete(key)
  const existing = inflight.get(refreshToken)
  if (existing) return existing.result

  const result = (async () => {
    try {
      const res = await fetch(`${getApiProxyUrl()}/api/platform/auth/refresh`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ refreshToken }),
        cache: 'no-store',
      })
      if (!res.ok) return null
      const data = await res.json()
      return { accessToken: data.accessToken, refreshToken: data.refreshToken, expiresIn: data.expiresIn } as IssuedTokens
    } catch {
      return null
    }
  })()
  inflight.set(refreshToken, { at: now, result })
  return result
}

/** Cuerpo de error con el formato único de la API (ADR 0003 §4), para respuestas que arma el propio BFF. */
export function errorBody(code: string, message: string) {
  return { code, message, errors: null, traceId: crypto.randomUUID() }
}
