import type { NextRequest, NextResponse } from 'next/server'

export const SESSION_COOKIE_NAME = 'vet_admin_token'

export function getApiProxyUrl(): string {
  return (process.env.API_PROXY_URL || 'http://localhost:8085').replace(/\/$/, '')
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
    const json = atob(padded)
    return JSON.parse(json) as JwtPayloadClaims
  } catch {
    return null
  }
}

export function isTokenActive(token: string | undefined): boolean {
  if (!token) return false
  const payload = decodeJwtPayload(token)
  if (!payload || payload.is_superadmin !== 'true') return false
  if (typeof payload.exp === 'number' && payload.exp * 1000 <= Date.now()) return false
  return true
}

export function setSessionCookie(res: NextResponse, req: NextRequest, token: string): void {
  const payload = decodeJwtPayload(token)
  const nowSec = Math.floor(Date.now() / 1000)
  const maxAge =
    typeof payload?.exp === 'number' && payload.exp > nowSec
      ? payload.exp - nowSec
      : 60 * 60 * 24

  res.cookies.set(SESSION_COOKIE_NAME, token, {
    httpOnly: true,
    sameSite: 'lax',
    secure: isSecureRequest(req),
    path: '/',
    maxAge,
  })
}

export function clearSessionCookie(res: NextResponse, req: NextRequest): void {
  res.cookies.set(SESSION_COOKIE_NAME, '', {
    httpOnly: true,
    sameSite: 'lax',
    secure: isSecureRequest(req),
    path: '/',
    maxAge: 0,
  })
}
