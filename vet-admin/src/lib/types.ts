export type PlatformRole = 'OWNER' | 'SUPPORT'

export type TenantStatus =
  | 'PROVISIONING'
  | 'TRIAL'
  | 'ACTIVE'
  | 'EXPIRED'
  | 'SUSPENDED'
  | 'CANCELLED'

export type PricingModel = 'Flat' | 'PerUnit' | 'Graduated' | 'Levels'
export type BillingCycle = 'Monthly' | 'Yearly'
export type PaymentStatus = 'PENDING' | 'PAID' | 'FAILED' | 'REFUNDED'

export interface PagedResponse<T> {
  items: T[]
  total: number
  page: number
  pageSize: number
}

export interface MessageResponse {
  message: string
}

// ---- Auth & Account ----

/** Respuesta del BFF al iniciar sesión: los tokens quedan en cookies HttpOnly. */
export interface LoginResponse {
  twoFactorSetupRequired?: boolean
  admin?: { id: string; name: string; email: string; role: PlatformRole; totpEnabled: boolean } | null
}

export interface AdminMe {
  id: string
  name: string
  email: string
  role: PlatformRole
  totpEnabled: boolean
  lastLoginAt: string | null
}

export interface TwoFactorSetup {
  secret: string
  otpAuthUri: string
}

// ---- Team ----

export interface TeamMember {
  id: string
  name: string
  email: string
  role: PlatformRole
  isEnabled: boolean
  totpEnabled: boolean
  lastLoginAt: string | null
  createdAt: string
}

export interface CreateTeamMemberInput {
  name: string
  email: string
  password: string
  role: PlatformRole
}

export interface UpdateTeamMemberInput {
  name?: string
  role?: PlatformRole
  isEnabled?: boolean
}

// ---- Dashboard ----

export interface ExpiringTrial {
  id: string
  slug: string
  name: string
  contactEmail: string | null
  trialEndsAt: string
  daysLeft: number
}

export interface SignupPoint {
  date: string
  count: number
}

export interface TenantListItem {
  id: string
  slug: string
  name: string
  schema: string
  status: TenantStatus
  storedStatus: TenantStatus
  trialEndsAt: string | null
  ruc: string | null
  contactEmail: string | null
  contactPhone: string | null
  usersCount: number
  branchesCount: number
  customersCount: number
  patientsCount: number
  createdAt: string
}

export interface PlatformDashboard {
  totalTenants: number
  byStatus: Record<string, number>
  newThisMonth: number
  expiringTrials: ExpiringTrial[]
  signupsLast30Days: SignupPoint[]
  recentSignups: TenantListItem[]
  mrr: number
  mrrCurrency: string
  byPlan: Record<string, number>
}

// ---- Tenants ----

export interface TenantUserItem {
  id: number
  /** Correo con el que inicia sesión. */
  loginEmail: string
  employeeName: string
  email: string
  roles: string[]
  isActive: boolean
}

export interface TenantBranchItem {
  id: number
  name: string
  location: string
}

export interface TenantDetail {
  id: string
  slug: string
  name: string
  schema: string
  status: TenantStatus
  storedStatus: TenantStatus
  trialEndsAt: string | null
  ruc: string | null
  contactEmail: string | null
  contactPhone: string | null
  internalNotes: string | null
  suspensionReason: string | null
  suspendedAt: string | null
  sessionsRevokedAt: string | null
  createdAt: string
  usersCount: number
  branchesCount: number
  customersCount: number
  patientsCount: number
  users: TenantUserItem[]
  branches: TenantBranchItem[]
}

export interface CreateTenantInput {
  slug: string
  name: string
  adminEmail: string
  adminPassword: string
  branchName?: string
  branchLocation?: string
  startActive?: boolean
  contactPhone?: string
  ruc?: string
}

export interface UpdateTenantInput {
  name: string
  ruc: string | null
  contactEmail: string | null
  contactPhone: string | null
  internalNotes: string | null
}

export interface ImpersonateResponse {
  token: string
  slug: string
  url: string
}

// ---- Plans & Addons ----

export interface AdminPlan {
  id: string
  code: string
  name: string
  monthlyPrice: number
  currency: string
  maxUsers: number
  maxBranches: number
  yearlyMonths: number
  bundleMinAddons: number
  bundleDiscountPercent: number
  features: string[]
  supportLevel: string
  highlighted: boolean
  isActive: boolean
  sortOrder: number
  tenantsCount: number
}

export interface SavePlanInput {
  code: string
  name: string
  monthlyPrice: number
  currency: string
  maxUsers: number
  maxBranches: number
  yearlyMonths: number
  bundleMinAddons: number
  bundleDiscountPercent: number
  features: string[]
  supportLevel: string
  highlighted: boolean
  isActive: boolean
  sortOrder: number
}

export interface AddonTier {
  upTo: number | null
  price: number
}

export interface AdminAddon {
  id: string
  code: string
  name: string
  description: string
  category: 'capacity' | 'feature'
  pricingModel: PricingModel
  unitPrice: number
  unitSize: number
  unitLabel: string
  tiers: AddonTier[]
  resource: string | null
  quotaMetric: string | null
  maxQuantity: number | null
  countsForBundle: boolean
  isActive: boolean
  sortOrder: number
  tenantsCount: number
}

export interface SaveAddonInput {
  code: string
  name: string
  description: string
  category: 'capacity' | 'feature'
  pricingModel: PricingModel
  unitPrice: number
  unitSize: number
  unitLabel: string
  tiers: AddonTier[]
  resource: string | null
  quotaMetric: string | null
  maxQuantity: number | null
  countsForBundle: boolean
  isActive: boolean
  sortOrder: number
}

export interface AddonSelection {
  code: string
  quantity: number
}

// ---- Subscriptions, Entitlements & Payments ----

export interface SubscriptionItem {
  code: string
  name: string
  quantity: number
  monthly: number
}

export interface Subscription {
  id: string
  planCode: string
  cycle: BillingCycle | string
  status: 'ACTIVE' | 'ENDED' | string
  price: number
  currency: string
  startedAt: string
  currentPeriodEnd: string
  endedAt: string | null
  source: string
  endReason: string | null
  cancelAtPeriodEnd: boolean
  items: SubscriptionItem[]
}

export interface UsageItem {
  used: number
  limit: number
}

export interface QuotaUsage {
  metric: string
  used: number
  limit: number
}

export interface TenantAddon {
  code: string
  name: string
  category: string
  quantity: number
  pendingQuantity: number | null
  unitLabel: string
}

export interface QuoteLine {
  code: string
  name: string
  category: string
  quantity: number
  unitLabel: string
  monthly: number
}

export interface Quote {
  planCode: string
  planName: string
  currency: string
  cycle: string
  lines: QuoteLine[]
  subtotal: number
  bundleDiscount: number
  monthly: number
  periodMonths: number
  periodTotal: number
}

export interface TenantEntitlements {
  status: TenantStatus
  planCode: string
  planName: string
  trialEndsAt: string | null
  renewsAt: string | null
  isTrial: boolean
  features: string[]
  addons: TenantAddon[]
  users: UsageItem
  branches: UsageItem
  quotas: QuotaUsage[]
  subscription: Subscription | null
  renewalQuote: Quote | null
}

export interface ManualActivationInput {
  planCode?: string
  cycle: BillingCycle
  amount?: number | null
  reference?: string | null
  note?: string | null
  addons?: AddonSelection[]
}

export interface Payment {
  id: string
  tenantId: string
  tenantName: string | null
  kind: string
  planCode: string
  cycle: string | null
  amount: number
  currency: string
  status: PaymentStatus
  method: string
  cardLast4: string | null
  reference: string
  invoiceNumber: string | null
  description: string
  failureReason: string | null
  createdAt: string
  paidAt: string | null
  refundedAt: string | null
}

export interface BillingJobResult {
  trialsExpired: number
  subscriptionsCancelled: number
  subscriptionsLapsed: number
  addonsApplied: number
}

// ---- Audit ----

export interface AuditLogEntry {
  id: string
  createdAt: string
  actorEmail: string
  action: string
  targetType: string
  targetId: string | null
  tenantId: string | null
  tenantName: string | null
  summary: string
  metadata: unknown | null
  ipAddress: string | null
}

// ---- System ----

export interface TenantMigrationStatus {
  tenantId: string
  slug: string
  name: string
  schema: string
  lastMigration: string | null
  status: string
  error: string | null
}

export interface SystemStatus {
  version: string
  environment: string
  serverTime: string
  uptimeSeconds: number
  databaseConnected: boolean
  databaseLatencyMs: number
  platformAppliedMigrations: number
  platformPendingMigrations: string[]
  latestTenantMigration: string | null
  tenants: TenantMigrationStatus[]
  billingJobLastRunAt: string | null
  billingJobLastResult: BillingJobResult | null
  billingJobEnabled: boolean
  simulatedPaymentsEnabled: boolean
}
