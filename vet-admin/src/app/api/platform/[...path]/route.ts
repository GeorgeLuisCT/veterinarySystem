import { NextResponse, type NextRequest } from 'next/server'
import {
  REFRESH_COOKIE_NAME,
  SESSION_COOKIE_NAME,
  clearSessionCookie,
  errorBody,
  getApiProxyUrl,
  refreshSession,
  setSessionCookies,
  type IssuedTokens,
} from '@/lib/session-cookie'

/**
 * Proxy del mismo origen hacia `/api/platform/*` del backend. Agrega el access token de la cookie HttpOnly y, si el
 * backend responde 401, renueva la sesión con el refresh y reintenta una vez. Las rutas de sesión (login, refresh,
 * logout, 2FA, cambio de contraseña) van por `/api/session/*`; por aquí solo pasan, sin sesión, la recuperación de
 * contraseña (forgot/reset).
 */
const PUBLIC_AUTH = new Set(['auth/forgot-password', 'auth/reset-password'])
const SESSION_ONLY = new Set([
  'auth/login',
  'auth/refresh',
  'auth/logout',
  'auth/2fa/setup',
  'auth/2fa/activate',
  'auth/change-password',
])
const FORWARDED_RESPONSE_HEADERS = ['content-type', 'content-disposition', 'retry-after']

async function forward(req: NextRequest, joined: string, accessToken: string | undefined, body?: ArrayBuffer) {
  const headers = new Headers()
  const contentType = req.headers.get('content-type')
  if (contentType) headers.set('content-type', contentType)
  if (accessToken) headers.set('authorization', `Bearer ${accessToken}`)
  const forwardedFor = req.headers.get('x-forwarded-for')
  if (forwardedFor) headers.set('x-forwarded-for', forwardedFor)
  headers.set('accept', req.headers.get('accept') || 'application/json')
  return fetch(`${getApiProxyUrl()}/api/platform/${joined}${req.nextUrl.search}`, {
    method: req.method,
    headers,
    body: body && body.byteLength > 0 ? body : undefined,
    cache: 'no-store',
  })
}

async function proxy(req: NextRequest, context: { params: Promise<{ path: string[] }> }) {
  const { path } = await context.params
  const joined = path.map(encodeURIComponent).join('/')
  if (SESSION_ONLY.has(joined)) {
    return NextResponse.json(errorBody('NOT_FOUND', 'Recurso no encontrado'), { status: 404 })
  }

  const accessToken = req.cookies.get(SESSION_COOKIE_NAME)?.value
  const refreshToken = req.cookies.get(REFRESH_COOKIE_NAME)?.value
  const isPublic = PUBLIC_AUTH.has(joined)
  const hasBody = req.method !== 'GET' && req.method !== 'HEAD'
  const body = hasBody ? await req.arrayBuffer() : undefined

  let upstream: Response
  let refreshed: IssuedTokens | null = null
  try {
    upstream = await forward(req, joined, isPublic ? undefined : accessToken, body)
    if (upstream.status === 401 && !isPublic && refreshToken) {
      refreshed = await refreshSession(refreshToken)
      if (refreshed) upstream = await forward(req, joined, refreshed.accessToken, body)
    }
  } catch {
    return NextResponse.json(errorBody('INTERNAL_ERROR', 'No se pudo comunicar con el backend de plataforma'), {
      status: 502,
    })
  }

  const headers = new Headers()
  for (const name of FORWARDED_RESPONSE_HEADERS) {
    const value = upstream.headers.get(name)
    if (value) headers.set(name, value)
  }
  const payload = upstream.status === 204 ? null : await upstream.arrayBuffer()
  const res = new NextResponse(payload, { status: upstream.status, headers })

  if (!isPublic && upstream.status === 401) clearSessionCookie(res, req)
  else if (refreshed) setSessionCookies(res, req, refreshed)
  return res
}

export const GET = proxy
export const POST = proxy
export const PUT = proxy
export const PATCH = proxy
export const DELETE = proxy
