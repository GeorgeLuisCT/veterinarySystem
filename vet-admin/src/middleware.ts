import { NextResponse, type NextRequest } from 'next/server'
import { clearSessionCookie, isTokenActive, SESSION_COOKIE_NAME } from '@/lib/session-cookie'

const PUBLIC_PATHS = ['/login']

export function middleware(req: NextRequest) {
  const { pathname, search } = req.nextUrl

  // Permitir rutas internas de Next, API y archivos estáticos
  if (
    pathname.startsWith('/_next') ||
    pathname.startsWith('/api') ||
    pathname === '/favicon.ico' ||
    /\.[a-zA-Z0-9]+$/.test(pathname)
  ) {
    return NextResponse.next()
  }

  const token = req.cookies.get(SESSION_COOKIE_NAME)?.value
  const authenticated = isTokenActive(token)
  const isPublic = PUBLIC_PATHS.some((p) => pathname === p || pathname.startsWith(`${p}/`))

  if (!authenticated && !isPublic) {
    const loginUrl = req.nextUrl.clone()
    loginUrl.pathname = '/login'
    const nextPath = `${pathname}${search}`
    if (nextPath && nextPath !== '/' && nextPath.startsWith('/') && !nextPath.startsWith('//')) {
      loginUrl.searchParams.set('next', nextPath)
    }
    const res = NextResponse.redirect(loginUrl)
    if (token) clearSessionCookie(res, req)
    return res
  }

  if (authenticated && pathname === '/login') {
    const homeUrl = req.nextUrl.clone()
    homeUrl.pathname = '/'
    homeUrl.search = ''
    return NextResponse.redirect(homeUrl)
  }

  return NextResponse.next()
}

export const config = {
  matcher: ['/((?!_next/static|_next/image|favicon.ico).*)'],
}
