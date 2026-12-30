import { NextResponse, type NextRequest } from 'next/server'
import {
  REFRESH_COOKIE_NAME,
  SESSION_COOKIE_NAME,
  clearSessionCookie,
  isTokenActive,
  refreshSession,
  setSessionCookies,
} from '@/lib/session-cookie'

const PUBLIC_PATHS = ['/login', '/forgot-password', '/reset-password']

export async function middleware(req: NextRequest) {
  const { pathname, search } = req.nextUrl

  if (
    pathname.startsWith('/_next') ||
    pathname.startsWith('/api') ||
    pathname === '/favicon.ico' ||
    /\.[a-zA-Z0-9]+$/.test(pathname)
  ) {
    return NextResponse.next()
  }

  const isPublic = PUBLIC_PATHS.some((p) => pathname === p || pathname.startsWith(`${p}/`))
  const token = req.cookies.get(SESSION_COOKIE_NAME)?.value
  let authenticated = isTokenActive(token)

  // Access vencido pero con refresh: se renueva aquí antes de mostrar la página.
  let renewed: Awaited<ReturnType<typeof refreshSession>> = null
  const refreshToken = req.cookies.get(REFRESH_COOKIE_NAME)?.value
  if (!authenticated && refreshToken && pathname !== '/reset-password') {
    renewed = await refreshSession(refreshToken)
    authenticated = renewed !== null
  }

  if (!authenticated && !isPublic) {
    const loginUrl = req.nextUrl.clone()
    loginUrl.pathname = '/login'
    loginUrl.search = ''
    const nextPath = `${pathname}${search}`
    if (nextPath && nextPath !== '/' && nextPath.startsWith('/') && !nextPath.startsWith('//')) {
      loginUrl.searchParams.set('next', nextPath)
    }
    const res = NextResponse.redirect(loginUrl)
    if (token || refreshToken) clearSessionCookie(res, req)
    return res
  }

  let res: NextResponse
  if (authenticated && pathname === '/login') {
    const homeUrl = req.nextUrl.clone()
    homeUrl.pathname = '/'
    homeUrl.search = ''
    res = NextResponse.redirect(homeUrl)
  } else if (renewed) {
    req.cookies.set(SESSION_COOKIE_NAME, renewed.accessToken)
    req.cookies.set(REFRESH_COOKIE_NAME, renewed.refreshToken)
    res = NextResponse.next({ request: { headers: req.headers } })
  } else {
    res = NextResponse.next()
  }
  if (renewed) setSessionCookies(res, req, renewed)
  return res
}

export const config = {
  matcher: ['/((?!_next/static|_next/image|favicon.ico).*)'],
}
