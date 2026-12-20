import type { PaymentStatus, TenantStatus } from './types'

export type StatusTone = 'success' | 'warning' | 'info' | 'danger' | 'neutral'

export function formatMoney(amount: number | null | undefined, currency = 'PEN'): string {
  if (amount == null || Number.isNaN(amount)) return '—'
  const prefix = currency === 'PEN' ? 'S/' : currency
  return `${prefix} ${amount.toLocaleString('es-PE', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  })}`
}

/** Instantes del backend: llegan en UTC con `Z` (ADR 0003 §5); un valor sin zona también se toma como UTC. */
function parseUtcDate(value: string): Date {
  const hasTz = /[zZ]|[+-]\d{2}:?\d{2}$/.test(value)
  return new Date(hasTz ? value : `${value}Z`)
}

const DATE_ONLY = /^\d{4}-\d{2}-\d{2}$/

export function formatDate(value: string | null | undefined): string {
  if (!value) return '—'
  // Fecha de calendario (sin hora): se muestra tal cual, sin pasar por UTC (si no, en Lima saldría el día anterior).
  if (DATE_ONLY.test(value)) {
    const [y, m, d] = value.split('-').map(Number)
    return new Intl.DateTimeFormat('es-PE', { day: '2-digit', month: 'short', year: 'numeric' }).format(new Date(y, m - 1, d))
  }
  const date = parseUtcDate(value)
  if (Number.isNaN(date.getTime())) return value
  return new Intl.DateTimeFormat('es-PE', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
    timeZone: 'America/Lima',
  }).format(date)
}

export function formatDateTime(value: string | null | undefined): string {
  if (!value) return '—'
  const date = parseUtcDate(value)
  if (Number.isNaN(date.getTime())) return value
  return new Intl.DateTimeFormat('es-PE', {
    day: '2-digit',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
    timeZone: 'America/Lima',
  }).format(date)
}

export function formatShortDay(isoDate: string): string {
  const [y, m, d] = isoDate.split('-').map(Number)
  if (!y || !m || !d) return isoDate
  return new Intl.DateTimeFormat('es-PE', { day: '2-digit', month: 'short' }).format(
    new Date(y, m - 1, d)
  )
}

export function formatUptime(seconds: number): string {
  if (seconds < 60) return `${seconds} s`
  const days = Math.floor(seconds / 86400)
  const hours = Math.floor((seconds % 86400) / 3600)
  const mins = Math.floor((seconds % 3600) / 60)
  const parts: string[] = []
  if (days > 0) parts.push(`${days} d`)
  if (hours > 0) parts.push(`${hours} h`)
  if (mins > 0 || parts.length === 0) parts.push(`${mins} min`)
  return parts.join(' ')
}

export function formatLimit(limit: number): string {
  return limit === -1 ? 'Ilimitado' : String(limit)
}

export const TENANT_STATUS_META: Record<TenantStatus, { label: string; tone: StatusTone }> = {
  ACTIVE: { label: 'Activa', tone: 'success' },
  TRIAL: { label: 'En prueba', tone: 'info' },
  EXPIRED: { label: 'Vencida', tone: 'warning' },
  SUSPENDED: { label: 'Suspendida', tone: 'danger' },
  CANCELLED: { label: 'Cancelada', tone: 'neutral' },
  PROVISIONING: { label: 'Creándose', tone: 'neutral' },
}

export const PAYMENT_STATUS_META: Record<PaymentStatus, { label: string; tone: StatusTone }> = {
  PAID: { label: 'Pagado', tone: 'success' },
  PENDING: { label: 'Pendiente', tone: 'warning' },
  FAILED: { label: 'Fallido', tone: 'danger' },
  REFUNDED: { label: 'Reembolsado', tone: 'neutral' },
}

export const ROLE_LABEL: Record<string, string> = {
  OWNER: 'Propietario',
  SUPPORT: 'Soporte',
  ROLE_ADMIN: 'Administrador',
  ROLE_VETERINARIAN: 'Veterinario',
  ROLE_RECEPTIONIST: 'Recepcionista',
  ROLE_GROOMER: 'Peluquero',
  ROLE_ASSISTANT: 'Asistente',
  ROLE_MANAGER: 'Gerente',
  ROLE_SUPERVISOR: 'Supervisor',
  ROLE_WAREHOUSE: 'Encargado de almacén',
  ROLE_CASHIER: 'Cajero',
  ROLE_USER: 'Usuario',
}

export const PAYMENT_METHOD_LABEL: Record<string, string> = {
  simulated_card: 'Tarjeta simulada',
  manual: 'Pago manual',
}

export const SUBSCRIPTION_SOURCE_LABEL: Record<string, string> = {
  checkout: 'Checkout web',
  trial_conversion: 'Conversión de prueba',
  admin_manual: 'Activación manual',
}

export const APP_PUBLIC_URL = (
  process.env.NEXT_PUBLIC_APP_URL || 'http://localhost:3100'
).replace(/\/$/, '')
