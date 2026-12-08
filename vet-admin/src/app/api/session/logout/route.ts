import { NextResponse, type NextRequest } from 'next/server'
import { clearSessionCookie } from '@/lib/session-cookie'

export async function POST(req: NextRequest) {
  const res = NextResponse.json({ ok: true })
  clearSessionCookie(res, req)
  return res
}
