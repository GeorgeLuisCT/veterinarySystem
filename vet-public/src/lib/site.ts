/**
 * Configuración pública de Gaedet Vet (`vet.gaedet.com`).
 * Las variables NEXT_PUBLIC_* se inlinean en el build; las de servidor (`INTERNAL_API_URL`, `API_PROXY_URL`)
 * se leen en tiempo de ejecución.
 */
const val = (v: string | undefined, fallback: string) => (v && v.trim() ? v.trim() : fallback)
const optional = (v: string | undefined) => (v && v.trim() ? v.trim() : null)

const isDev = process.env.NODE_ENV === 'development'

export const SITE_URL = val(
  process.env.NEXT_PUBLIC_SITE_URL,
  isDev ? 'http://localhost:3101' : 'https://vet.gaedet.com',
).replace(/\/$/, '')

export const APP_URL = val(
  process.env.NEXT_PUBLIC_APP_URL,
  isDev ? 'http://localhost:3100' : 'https://vet-app.gaedet.com',
).replace(/\/$/, '')

/** Host mostrado en la vista previa del registro (ADR 0002). */
export const APP_DISPLAY_HOST = 'vet-app.gaedet.com'

export const BRAND_NAME = 'Gaedet Vet'
export const TRIAL_DAYS = 14

export const CONTACT = {
  email: val(process.env.NEXT_PUBLIC_CONTACT_EMAIL, 'contacto@vet.gaedet.com'),
  whatsappDisplay: val(process.env.NEXT_PUBLIC_WHATSAPP_DISPLAY, '+51 999 000 000'),
  whatsappDigits: val(process.env.NEXT_PUBLIC_WHATSAPP_NUMBER, '51999000000'),
  schedule: 'Lun–Vie 9:00–18:00 (hora Perú)',
}

export const SOCIAL = [
  { key: 'linkedin', label: 'LinkedIn', url: optional(process.env.NEXT_PUBLIC_LINKEDIN_URL) },
  { key: 'facebook', label: 'Facebook', url: optional(process.env.NEXT_PUBLIC_FACEBOOK_URL) },
  { key: 'instagram', label: 'Instagram', url: optional(process.env.NEXT_PUBLIC_INSTAGRAM_URL) },
].filter((s): s is { key: string; label: string; url: string } => s.url !== null)

export const SLUG_REGEX = /^[a-z][a-z0-9-]{1,38}[a-z0-9]$/

/** Misma lista reservada que valida el backend (`TenantSchema.cs`) y la app (`services/tenant.ts`). */
export const RESERVED_SLUGS = new Set([
  'api', 'app', 'admin', 'login', 'logout', 'registro', 'signup', 'dashboard', 'landing', 'static', 'public',
  'assets', 'images', 'favicon', 'robots', 'sitemap', 'www', 'demo', 'soporte', 'help', 'status',
])

export function clinicLoginUrl(loginPath: string): string {
  const normalized = loginPath.startsWith('/') ? loginPath : `/${loginPath}`
  return `${APP_URL}${normalized}`
}
