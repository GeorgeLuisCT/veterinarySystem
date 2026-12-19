import { NextResponse, type NextRequest } from 'next/server'
import { errorBody, getApiProxyUrl } from './session-cookie'

export async function readJson(req: NextRequest): Promise<Record<string, unknown> | null> {
  try {
    const body = await req.json()
    return body && typeof body === 'object' ? (body as Record<string, unknown>) : null
  } catch {
    return null
  }
}

export function badInput(): NextResponse {
  return NextResponse.json(errorBody('BAD_INPUT', 'El cuerpo de la solicitud no es un JSON válido'), { status: 400 })
}

export function unreachable(): NextResponse {
  return NextResponse.json(errorBody('INTERNAL_ERROR', 'No se pudo conectar con el servidor de plataforma'), {
    status: 502,
  })
}

export async function postPlatform(
  req: NextRequest,
  path: string,
  body: unknown,
  accessToken?: string
): Promise<Response> {
  const headers: Record<string, string> = { 'Content-Type': 'application/json' }
  const forwardedFor = req.headers.get('x-forwarded-for')
  if (forwardedFor) headers['X-Forwarded-For'] = forwardedFor
  if (accessToken) headers.Authorization = `Bearer ${accessToken}`
  return fetch(`${getApiProxyUrl()}/api/platform/${path}`, {
    method: 'POST',
    headers,
    body: JSON.stringify(body),
    cache: 'no-store',
  })
}

export async function relay(upstream: Response): Promise<NextResponse> {
  const text = await upstream.text()
  if (!text) return new NextResponse(null, { status: upstream.status })
  try {
    const res = NextResponse.json(JSON.parse(text), { status: upstream.status })
    const retryAfter = upstream.headers.get('retry-after')
    if (retryAfter) res.headers.set('retry-after', retryAfter)
    return res
  } catch {
    return NextResponse.json(errorBody('INTERNAL_ERROR', 'Respuesta inesperada del servidor'), { status: 502 })
  }
}
