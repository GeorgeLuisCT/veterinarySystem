import { NextResponse, type NextRequest } from 'next/server'
import { getApiProxyUrl, setSessionCookie } from '@/lib/session-cookie'

export async function POST(req: NextRequest) {
  let body: unknown
  try {
    body = await req.json()
  } catch {
    return NextResponse.json(
      { error: 'Solicitud inválida', message: 'El cuerpo debe ser JSON válido.', code: 'bad_request' },
      { status: 400 }
    )
  }

  const headers: Record<string, string> = { 'Content-Type': 'application/json' }
  const forwardedFor = req.headers.get('x-forwarded-for')
  if (forwardedFor) headers['X-Forwarded-For'] = forwardedFor

  try {
    const upstream = await fetch(`${getApiProxyUrl()}/api/platform/auth/login`, {
      method: 'POST',
      headers,
      body: JSON.stringify(body),
      cache: 'no-store',
    })

    const text = await upstream.text()
    let data: Record<string, unknown> = {}
    try {
      data = text ? (JSON.parse(text) as Record<string, unknown>) : {}
    } catch {
      data = { message: text || 'Respuesta inesperada del servidor' }
    }

    if (!upstream.ok) {
      return NextResponse.json(data, { status: upstream.status })
    }

    const token = typeof data.token === 'string' ? data.token : ''
    if (!token) {
      return NextResponse.json(
        { error: 'Error de autenticación', message: 'El servidor no devolvió un token de sesión.' },
        { status: 502 }
      )
    }

    const res = NextResponse.json({
      name: data.name,
      email: data.email,
      role: data.role,
      totpEnabled: Boolean(data.totpEnabled),
    })
    setSessionCookie(res, req, token)
    return res
  } catch {
    return NextResponse.json(
      { error: 'Sin conexión', message: 'No se pudo conectar con el servidor de plataforma.' },
      { status: 502 }
    )
  }
}
