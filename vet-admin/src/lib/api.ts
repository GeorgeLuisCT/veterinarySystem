import type {
  AddonSelection,
  AdminAddon,
  AdminMe,
  AdminPlan,
  AuditLogEntry,
  BillingJobResult,
  CreateTeamMemberInput,
  CreateTenantInput,
  ImpersonateResponse,
  LoginResponse,
  ManualActivationInput,
  MessageResponse,
  PagedResponse,
  Payment,
  PlatformDashboard,
  SaveAddonInput,
  SavePlanInput,
  Subscription,
  SystemStatus,
  TeamMember,
  TenantDetail,
  TenantEntitlements,
  TenantListItem,
  TwoFactorSetup,
  UpdateTeamMemberInput,
  UpdateTenantInput,
} from './types'

/** Error de la API con el cuerpo único `{code, message, errors, traceId}` (ADR 0003 §4). */
export class ApiError extends Error {
  status: number
  code?: string
  errors: FieldError[]
  traceId?: string

  constructor(status: number, message: string, code?: string, errors: FieldError[] = [], traceId?: string) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.code = code
    this.errors = errors
    this.traceId = traceId
  }

  fieldError(field: string): string | undefined {
    return this.errors.find((e) => e.field === field)?.message
  }
}

interface RequestOptions {
  method?: string
  body?: unknown
  skipAuthRedirect?: boolean
}

export interface FieldError {
  field: string
  message: string
}

let redirectingToLogin = false

async function send(url: string, method: string, body: unknown): Promise<Response> {
  return fetch(url, {
    method,
    headers: body !== undefined ? { 'Content-Type': 'application/json' } : undefined,
    body: body !== undefined ? JSON.stringify(body) : undefined,
    credentials: 'same-origin',
    cache: 'no-store',
  })
}

async function request<T>(url: string, options: RequestOptions = {}): Promise<T> {
  const { method = 'GET', body, skipAuthRedirect = false } = options
  let res = await send(url, method, body)
  // Las rutas de /api/session no renuevan solas: se renueva una vez y se reintenta.
  if (res.status === 401 && !skipAuthRedirect && url.startsWith('/api/session/')) {
    const renewed = await fetch('/api/session/refresh', { method: 'POST', credentials: 'same-origin' })
    if (renewed.ok) res = await send(url, method, body)
  }

  const text = await res.text()
  let data: Record<string, unknown> | null = null
  try {
    data = text ? (JSON.parse(text) as Record<string, unknown>) : null
  } catch {
    data = null
  }

  if (!res.ok) {
    const code = typeof data?.code === 'string' ? data.code : undefined
    let message =
      (typeof data?.message === 'string' && data.message) ||
      (typeof data?.error === 'string' && data.error) ||
      `Error ${res.status}`

    if (res.status === 429) {
      message =
        typeof data?.message === 'string' && data.message
          ? data.message
          : 'Demasiados intentos. Espera unos minutos antes de volver a intentarlo.'
    }

    if (res.status === 401 && !skipAuthRedirect && typeof window !== 'undefined') {
      if (!redirectingToLogin) {
        redirectingToLogin = true
        void fetch('/api/session/logout', { method: 'POST', credentials: 'same-origin' }).finally(
          () => {
            const reason = code === 'SESSION_REVOKED' ? 'session_revoked' : 'expired'
            window.location.replace(`/login?reason=${reason}`)
          }
        )
      }
    }

    const errors = Array.isArray(data?.errors) ? (data.errors as FieldError[]) : []
    const traceId = typeof data?.traceId === 'string' ? data.traceId : undefined
    throw new ApiError(res.status, message, code, errors, traceId)
  }

  return data as T
}

function buildQuery(params: Record<string, string | number | undefined | null>): string {
  const search = new URLSearchParams()
  for (const [k, v] of Object.entries(params)) {
    if (v !== undefined && v !== null && v !== '') {
      search.set(k, String(v))
    }
  }
  const qs = search.toString()
  return qs ? `?${qs}` : ''
}

export function getErrorMessage(err: unknown, fallback = 'Ocurrió un error inesperado.'): string {
  if (err instanceof ApiError) return err.message
  if (err instanceof Error && err.message) return err.message
  return fallback
}

// ---- Sesión (rutas Next.js con cookie httpOnly) ----

export const sessionApi = {
  login: (email: string, password: string, code?: string) =>
    request<LoginResponse>('/api/session/login', {
      method: 'POST',
      body: code ? { email, password, code } : { email, password },
      skipAuthRedirect: true,
    }),
  /** 2FA obligatorio: clave y QR para la primera configuración (tras validar la contraseña). */
  setup2fa: () => request<TwoFactorSetup>('/api/session/2fa/setup', { method: 'POST', skipAuthRedirect: true }),
  activate2fa: (code: string) =>
    request<LoginResponse>('/api/session/2fa/activate', { method: 'POST', body: { code }, skipAuthRedirect: true }),
  changePassword: (currentPassword: string, newPassword: string) =>
    request<MessageResponse>('/api/session/change-password', {
      method: 'POST',
      body: { currentPassword, newPassword },
    }),
  forgotPassword: (email: string) =>
    request<MessageResponse>('/api/platform/auth/forgot-password', {
      method: 'POST',
      body: { email },
      skipAuthRedirect: true,
    }),
  resetPassword: (token: string, newPassword: string) =>
    request<MessageResponse>('/api/platform/auth/reset-password', {
      method: 'POST',
      body: { token, newPassword },
      skipAuthRedirect: true,
    }),
  logout: () =>
    request<{ ok: boolean }>('/api/session/logout', {
      method: 'POST',
      skipAuthRedirect: true,
    }),
}

// ---- Plataforma (a través del proxy Next.js -> backend) ----

export const platformApi = {
  // Mi cuenta
  me: () => request<AdminMe>('/api/platform/me'),

  // Resumen
  dashboard: () => request<PlatformDashboard>('/api/platform/dashboard'),

  // Clínicas
  listTenants: (params: {
    search?: string
    status?: string
    sort?: string
    page?: number
    pageSize?: number
  }) => request<PagedResponse<TenantListItem>>(`/api/platform/tenants${buildQuery(params)}`),
  getTenant: (id: string) => request<TenantDetail>(`/api/platform/tenants/${id}`),
  createTenant: (input: CreateTenantInput) =>
    request<TenantDetail>('/api/platform/tenants', { method: 'POST', body: input }),
  updateTenant: (id: string, input: UpdateTenantInput) =>
    request<TenantDetail>(`/api/platform/tenants/${id}`, { method: 'PUT', body: input }),
  suspendTenant: (id: string, reason: string) =>
    request<TenantDetail>(`/api/platform/tenants/${id}/suspend`, {
      method: 'POST',
      body: { reason },
    }),
  reactivateTenant: (id: string) =>
    request<TenantDetail>(`/api/platform/tenants/${id}/reactivate`, { method: 'POST' }),
  extendTrial: (id: string, days: number) =>
    request<TenantDetail>(`/api/platform/tenants/${id}/extend-trial`, {
      method: 'POST',
      body: { days },
    }),
  revokeTenantSessions: (id: string) =>
    request<MessageResponse>(`/api/platform/tenants/${id}/revoke-sessions`, { method: 'POST' }),
  setTenantUserEnabled: (tenantId: string, userId: number, isEnabled: boolean) =>
    request<MessageResponse>(`/api/platform/tenants/${tenantId}/users/${userId}/enabled`, {
      method: 'PUT',
      body: { isEnabled },
    }),
  impersonateTenant: (id: string, reason: string) =>
    request<ImpersonateResponse>(`/api/platform/tenants/${id}/impersonate`, {
      method: 'POST',
      body: { reason },
    }),
  tenantSubscriptions: (id: string) =>
    request<Subscription[]>(`/api/platform/tenants/${id}/subscriptions`),
  tenantEntitlements: (id: string) =>
    request<TenantEntitlements>(`/api/platform/tenants/${id}/entitlements`),
  setTenantAddons: (id: string, addons: AddonSelection[], reason?: string) =>
    request<TenantEntitlements>(`/api/platform/tenants/${id}/addons`, {
      method: 'PUT',
      body: { addons, reason: reason?.trim() || null },
    }),
  activateTenantManual: (id: string, input: ManualActivationInput) =>
    request<Payment>(`/api/platform/tenants/${id}/activate`, { method: 'POST', body: input }),

  // Planes y módulos
  listPlans: () => request<AdminPlan[]>('/api/platform/plans'),
  createPlan: (input: SavePlanInput) =>
    request<AdminPlan>('/api/platform/plans', { method: 'POST', body: input }),
  updatePlan: (id: string, input: SavePlanInput) =>
    request<AdminPlan>(`/api/platform/plans/${id}`, { method: 'PUT', body: input }),
  listAddons: () => request<AdminAddon[]>('/api/platform/addons'),
  createAddon: (input: SaveAddonInput) =>
    request<AdminAddon>('/api/platform/addons', { method: 'POST', body: input }),
  updateAddon: (id: string, input: SaveAddonInput) =>
    request<AdminAddon>(`/api/platform/addons/${id}`, { method: 'PUT', body: input }),

  // Pagos
  listPayments: (params: {
    search?: string
    status?: string
    tenantId?: string
    page?: number
    pageSize?: number
  }) => request<PagedResponse<Payment>>(`/api/platform/payments${buildQuery(params)}`),
  refundPayment: (id: string) =>
    request<Payment>(`/api/platform/payments/${id}/refund`, { method: 'POST' }),

  // Auditoría
  listAuditLogs: (params: {
    tenantId?: string
    action?: string
    actor?: string
    from?: string
    to?: string
    page?: number
    pageSize?: number
  }) => request<PagedResponse<AuditLogEntry>>(`/api/platform/audit-log${buildQuery(params)}`),

  // Equipo (solo OWNER)
  listTeam: () => request<TeamMember[]>('/api/platform/team'),
  createTeamMember: (input: CreateTeamMemberInput) =>
    request<TeamMember>('/api/platform/team', { method: 'POST', body: input }),
  updateTeamMember: (id: string, input: UpdateTeamMemberInput) =>
    request<TeamMember>(`/api/platform/team/${id}`, { method: 'PUT', body: input }),
  resetTeamPassword: (id: string, newPassword: string) =>
    request<MessageResponse>(`/api/platform/team/${id}/reset-password`, {
      method: 'POST',
      body: { newPassword },
    }),
  resetTeam2fa: (id: string) =>
    request<MessageResponse>(`/api/platform/team/${id}/2fa`, { method: 'DELETE' }),

  // Sistema y job
  systemStatus: () => request<SystemStatus>('/api/platform/system'),
  runBillingJob: () => request<BillingJobResult>('/api/platform/billing/run-job', { method: 'POST' }),
}
