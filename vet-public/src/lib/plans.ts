export interface Plan {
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
}

export type PricingModel = 'Flat' | 'PerUnit' | 'Graduated' | 'Levels'

export interface AddonTier {
  upTo: number | null
  price: number
}

export interface Addon {
  code: string
  name: string
  description: string
  category: 'capacity' | 'feature'
  pricingModel: PricingModel
  unitPrice: number
  unitSize: number
  unitLabel: string
  tiers: AddonTier[]
  resource: 'users' | 'branches' | null
  quotaMetric: string | null
  maxQuantity: number | null
  countsForBundle: boolean
  sortOrder: number
}

export interface PlansCatalogResponse {
  plan: Plan | null
  plans: Plan[]
  addons: Addon[]
}

export interface Pricing {
  plan: Plan
  addons: Addon[]
}

export interface QuoteLine {
  code: string
  name: string
  category: string
  quantity: number
  unitLabel: string
  monthly: number
}

export interface QuoteResult {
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

export interface AddonSelectionItem {
  code: string
  quantity: number
}

/** Respaldo solo para la portada y /funcionalidades si la API no está disponible en build/SSR. /precios no usa esto. */
const FALLBACK: Pricing = {
  plan: {
    code: 'clinica',
    name: 'Clínica',
    monthlyPrice: 79,
    currency: 'PEN',
    maxUsers: 3,
    maxBranches: 1,
    yearlyMonths: 10,
    bundleMinAddons: 3,
    bundleDiscountPercent: 10,
    supportLevel: 'email',
    highlighted: true,
    isActive: true,
    features: [
      'patients', 'customers', 'appointments', 'clinical_attentions',
      'medical_records', 'reminders', 'inventory', 'sales', 'cashbox',
      'finance', 'employees', 'public_portal_history',
    ],
  },
  addons: [
    {
      code: 'extra_users',
      name: 'Usuarios adicionales',
      description: 'Cuentas adicionales para el equipo de la clínica, en bloques de 5 usuarios activos.',
      category: 'capacity',
      pricingModel: 'PerUnit',
      unitPrice: 15,
      unitSize: 5,
      unitLabel: 'usuarios',
      tiers: [],
      resource: 'users',
      quotaMetric: null,
      maxQuantity: null,
      countsForBundle: false,
      sortOrder: 10,
    },
    {
      code: 'extra_branches',
      name: 'Sucursales adicionales',
      description: 'Sedes adicionales con operación independiente y gestión consolidada.',
      category: 'capacity',
      pricingModel: 'PerUnit',
      unitPrice: 39,
      unitSize: 1,
      unitLabel: 'sucursales',
      tiers: [],
      resource: 'branches',
      quotaMetric: null,
      maxQuantity: 50,
      countsForBundle: false,
      sortOrder: 20,
    },
    {
      code: 'fieldwork',
      name: 'Veterinaria de campo',
      description: 'Gestión de zonas geográficas, fincas, vehículos, stock móvil, visitas, tareas y rutas de campo.',
      category: 'feature',
      pricingModel: 'Flat',
      unitPrice: 39,
      unitSize: 1,
      unitLabel: '',
      tiers: [],
      resource: null,
      quotaMetric: null,
      maxQuantity: null,
      countsForBundle: true,
      sortOrder: 30,
    },
    {
      code: 'grooming',
      name: 'Peluquería',
      description: 'Sesiones de peluquería y estética canina/felina con control de materiales y facturación.',
      category: 'feature',
      pricingModel: 'Flat',
      unitPrice: 19,
      unitSize: 1,
      unitLabel: '',
      tiers: [],
      resource: null,
      quotaMetric: null,
      maxQuantity: null,
      countsForBundle: true,
      sortOrder: 40,
    },
    {
      code: 'hospitalization',
      name: 'Hospitalización y quirófano',
      description: 'Jaulas, internamientos, notas de evolución, signos vitales, tratamientos y reportes quirúrgicos.',
      category: 'feature',
      pricingModel: 'Flat',
      unitPrice: 29,
      unitSize: 1,
      unitLabel: '',
      tiers: [],
      resource: null,
      quotaMetric: null,
      maxQuantity: null,
      countsForBundle: true,
      sortOrder: 50,
    },
    {
      code: 'laboratory',
      name: 'Laboratorio',
      description: 'Catálogo de pruebas de laboratorio, solicitudes y registro de resultados clínicos.',
      category: 'feature',
      pricingModel: 'Flat',
      unitPrice: 19,
      unitSize: 1,
      unitLabel: '',
      tiers: [],
      resource: null,
      quotaMetric: null,
      maxQuantity: null,
      countsForBundle: true,
      sortOrder: 60,
    },
    {
      code: 'advanced_reports',
      name: 'Reportes avanzados',
      description: 'Panel analítico consolidado por módulo (ventas, clínica, inventario, caja, finanzas y campo).',
      category: 'feature',
      pricingModel: 'Flat',
      unitPrice: 29,
      unitSize: 1,
      unitLabel: '',
      tiers: [],
      resource: null,
      quotaMetric: null,
      maxQuantity: null,
      countsForBundle: true,
      sortOrder: 70,
    },
    {
      code: 'online_booking',
      name: 'Citas en línea',
      description: 'Reserva de citas por internet desde el portal público de la clínica.',
      category: 'feature',
      pricingModel: 'Flat',
      unitPrice: 19,
      unitSize: 1,
      unitLabel: '',
      tiers: [],
      resource: null,
      quotaMetric: null,
      maxQuantity: null,
      countsForBundle: true,
      sortOrder: 80,
    },
  ],
}

function serverApiBase(): string {
  return (process.env.INTERNAL_API_URL || process.env.API_PROXY_URL || 'http://localhost:8085').replace(/\/$/, '')
}

/**
 * Obtiene el plan base y catálogo de módulos desde `/api/public/plans`.
 * En el navegador llama al mismo origen (`/api/public/plans`, ADR 0002).
 * En SSR/ISR llama al backend interno.
 */
export async function fetchPricing(
  baseUrl?: string,
  init: RequestInit = { next: { revalidate: 300 } },
): Promise<Pricing | null> {
  const url = baseUrl !== undefined
    ? `${baseUrl.replace(/\/$/, '')}/api/public/plans`
    : `${serverApiBase()}/api/public/plans`

  try {
    const res = await fetch(url, init)
    if (!res.ok) return null
    const data = (await res.json()) as PlansCatalogResponse
    const plan = data.plan ?? data.plans?.find((p) => p.isActive) ?? null
    if (!plan || !Array.isArray(data.addons)) return null
    return { plan, addons: data.addons }
  } catch {
    return null
  }
}

export async function getPricing(): Promise<Pricing> {
  return (await fetchPricing()) ?? FALLBACK
}

/** Cotización oficial desde el backend (`POST /api/public/plans/quote`) en el mismo host. */
export async function fetchQuote(
  planCode: string,
  cycle: 'Monthly' | 'Yearly',
  addons: AddonSelectionItem[],
  signal?: AbortSignal,
): Promise<QuoteResult | null> {
  try {
    const res = await fetch('/api/public/plans/quote', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ planCode, cycle, addons }),
      signal,
    })
    if (!res.ok) return null
    return (await res.json()) as QuoteResult
  } catch {
    return null
  }
}

export function money(n: number, currency = 'PEN'): string {
  const prefix = currency === 'PEN' ? 'S/' : currency
  return `${prefix} ${n.toLocaleString('es-PE', {
    minimumFractionDigits: Number.isInteger(n) ? 0 : 2,
    maximumFractionDigits: 2,
  })}`
}

export function includedFor(plan: Plan, resource: Addon['resource']): number {
  switch (resource) {
    case 'users':
      return plan.maxUsers
    case 'branches':
      return plan.maxBranches
    default:
      return 0
  }
}

export function addonFromPrice(a: Addon): number {
  if ((a.pricingModel === 'Levels' || a.pricingModel === 'Graduated') && a.tiers.length > 0) {
    return Math.min(...a.tiers.map((t) => t.price))
  }
  return a.unitPrice
}

/** Estimación instantánea local mientras responde `POST /api/public/plans/quote`. */
export function estimateQuoteLocally(
  plan: Plan,
  addons: Addon[],
  selection: Record<string, number>,
  cycle: 'Monthly' | 'Yearly',
): QuoteResult {
  const lines: QuoteLine[] = [
    {
      code: plan.code,
      name: `Plan ${plan.name}`,
      category: 'base',
      quantity: 1,
      unitLabel: '',
      monthly: plan.monthlyPrice,
    },
  ]

  let bundleBase = 0
  let bundleCount = 0

  for (const a of [...addons].sort((x, y) => x.sortOrder - y.sortOrder)) {
    const rawQty = selection[a.code] ?? 0
    if (rawQty <= 0) continue

    let normalizedQty = rawQty
    let monthly = 0

    if (a.pricingModel === 'Flat') {
      normalizedQty = 1
      monthly = a.unitPrice
    } else if (a.pricingModel === 'PerUnit') {
      const step = Math.max(1, a.unitSize)
      const blocks = Math.ceil(rawQty / step)
      normalizedQty = blocks * step
      monthly = blocks * a.unitPrice
    } else if (a.pricingModel === 'Levels') {
      const tier = a.tiers.find((t) => t.upTo === rawQty) ?? a.tiers[0]
      normalizedQty = tier?.upTo ?? rawQty
      monthly = tier?.price ?? 0
    } else if (a.pricingModel === 'Graduated') {
      const included = Math.max(0, includedFor(plan, a.resource))
      const from = included + 1
      const to = included + rawQty
      let total = 0
      let prev = 0
      for (const t of [...a.tiers].sort((x, y) => (x.upTo ?? Infinity) - (y.upTo ?? Infinity))) {
        const top = t.upTo ?? Infinity
        const lo = Math.max(from, prev + 1)
        const hi = Math.min(to, top)
        if (hi >= lo) total += (hi - lo + 1) * t.price
        prev = top
        if (top >= to) break
      }
      monthly = total
    }

    monthly = Math.round(monthly * 100) / 100
    lines.push({
      code: a.code,
      name: a.name,
      category: a.category,
      quantity: normalizedQty,
      unitLabel: a.unitLabel,
      monthly,
    })

    if (a.countsForBundle) {
      bundleBase += monthly
      bundleCount++
    }
  }

  const subtotal = Math.round(lines.reduce((acc, l) => acc + l.monthly, 0) * 100) / 100
  const bundleDiscount =
    plan.bundleMinAddons > 0 && bundleCount >= plan.bundleMinAddons
      ? Math.round(bundleBase * plan.bundleDiscountPercent) / 100
      : 0
  const monthly = Math.round((subtotal - bundleDiscount) * 100) / 100
  const periodMonths = cycle === 'Yearly' ? Math.max(1, plan.yearlyMonths) : 1
  const periodTotal = Math.round(monthly * periodMonths * 100) / 100

  return {
    planCode: plan.code,
    planName: plan.name,
    currency: plan.currency,
    cycle,
    lines,
    subtotal,
    bundleDiscount,
    monthly,
    periodMonths,
    periodTotal,
  }
}

/** Lo que siempre viene incluido en el plan base de Gaedet Vet. */
export const BASE_INCLUDED_ITEMS: string[] = [
  'Agenda, recepción y recordatorios de vacunas y controles',
  'Clientes y fichas de mascotas con historial clínico digital',
  'Consultorio con diagnósticos, recetas y planes de salud',
  'Punto de venta, ventas pendientes e historial de ventas',
  'Caja por turno con apertura, movimientos y cierres',
  'Inventario, compras, proveedores y kardex por sucursal',
  'Finanzas: cuentas de tesorería y cuentas por pagar',
  'Portal del cliente para consultar el historial clínico',
  'Roles, personal y configuración adaptable de catálogos',
]
