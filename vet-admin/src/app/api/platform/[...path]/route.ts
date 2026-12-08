import { NextResponse, type NextRequest } from 'next/server'
import { clearSessionCookie, getApiProxyUrl, SESSION_COOKIE_NAME } from '@/lib/session-cookie'

async function proxy(req: NextRequest, context: { params: Promise<{ path: string[] }> }) {
  const { path } = await context.params
  const joined = path.join('/')

  // Evita exponer auth/login por el proxy sin establecer cookie (se usa /api/session/login)
  const cookieToken = req.cookies.get(SESSION_COOKIE_NAME)?.value
  const incomingAuth = req.headers.get('authorization')
  const authHeader = cookieToken ? `Bearer ${cookieToken}` : incomingAuth

  if (!authHeader && joined !== 'auth/login') {
    const res = NextResponse.json(
      { error: 'No autorizado', message: 'Tu sesión no está activa. Inicia sesión nuevamente.', code: 'unauthorized' },
      { status: 401 }
    )
    if (cookieToken) clearSessionCookie(res, req)
    return res
  }

  const targetUrl = `${getApiProxyUrl()}/api/platform/${joined}${req.nextUrl.search}`
  const headers = new Headers()
  const contentType = req.headers.get('content-type')
  if (contentType) headers.set('content-type', contentType)
  if (authHeader) headers.set('authorization', authHeader)
  const forwardedFor = req.headers.get('x-forwarded-for')
  if (forwardedFor) headers.set('x-forwarded-for', forwardedFor)
  headers.set('accept', req.headers.get('accept') || 'application/json')

  const hasBody = req.method !== 'GET' && req.method !== 'HEAD'
  const body = hasBody ? await req.arrayBuffer() : undefined

  try {
    const upstream = await fetch(targetUrl, {
      method: req.method,
      headers,
      body: hasBody && body && body.byteLength > 0 ? body : undefined,
      cache: 'no-store',
    })

    const upstreamContentType = upstream.headers.get('content-type') || 'application/json'
    const payload = await upstream.arrayBuffer()
    const res = new NextResponse(payload, {
      status: upstream.status,
      headers: { 'content-type': upstreamContentType },
    })

    if (upstream.status === 401 && cookieToken) {
      clearSessionCookie(res, req)
    }

    return res
  } catch {
    return NextResponse.json(
      { error: 'Sin conexión', message: 'No se pudo comunicar con el backend de plataforma.' },
      { status: 502 }
    )
  }
}

export const GET = proxy
export const POST = proxy
export const PUT = proxy
export const PATCH = proxy
export const DELETE = proxy
