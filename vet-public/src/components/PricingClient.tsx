'use client'

import Link from 'next/link'
import { useCallback, useEffect, useMemo, useState } from 'react'
import { Check, Loader2, Minus, Plus, RefreshCw } from 'lucide-react'
import {
  BASE_INCLUDED_ITEMS,
  addonFromPrice,
  estimateQuoteLocally,
  fetchPricing,
  fetchQuote,
  includedFor,
  money,
  type Addon,
  type AddonSelectionItem,
  type Plan,
  type Pricing,
  type QuoteResult,
} from '@/lib/plans'
import { TRIAL_DAYS } from '@/lib/site'

type Cycle = 'Monthly' | 'Yearly'

interface ClinicSize {
  users: number
  branches: number
}

const PRESETS: { label: string; size: ClinicSize; modules: string[] }[] = [
  {
    label: 'Consultorio pequeño',
    size: { users: 3, branches: 1 },
    modules: [],
  },
  {
    label: 'Clínica completa',
    size: { users: 8, branches: 1 },
    modules: ['laboratory', 'hospitalization', 'grooming'],
  },
  {
    label: 'Red multi-sede',
    size: { users: 15, branches: 3 },
    modules: ['laboratory', 'hospitalization', 'advanced_reports', 'online_booking'],
  },
]

function extraFor(plan: Plan, addon: Addon, wanted: number): number {
  const included = includedFor(plan, addon.resource)
  if (included === -1) return 0
  const excess = Math.max(0, wanted - included)
  if (excess === 0) return 0
  const step = Math.max(1, addon.unitSize)
  return Math.ceil(excess / step) * step
}

function Stepper({
  label,
  value,
  min,
  max,
  onChange,
  hint,
}: {
  label: string
  value: number
  min: number
  max: number
  onChange: (v: number) => void
  hint: string
}) {
  const id = `calc-${label.toLowerCase()}`
  return (
    <div className="rounded-lg border border-border bg-card p-4">
      <label htmlFor={id} className="mb-2 block text-sm font-medium text-foreground">
        {label}
      </label>
      <div className="flex items-center gap-2">
        <button
          type="button"
          aria-label={`Reducir ${label.toLowerCase()}`}
          onClick={() => onChange(Math.max(min, value - 1))}
          disabled={value <= min}
          className="flex h-9 w-9 shrink-0 items-center justify-center rounded-md border border-border bg-background text-foreground transition-colors hover:bg-muted disabled:opacity-40"
        >
          <Minus className="h-4 w-4" />
        </button>
        <input
          id={id}
          type="number"
          min={min}
          max={max}
          value={value}
          onFocus={(e) => e.target.select()}
          onChange={(e) => onChange(Math.max(min, Math.min(max, Number(e.target.value) || min)))}
          className="h-9 w-full min-w-0 rounded-md border border-input bg-background px-3 text-center text-sm font-semibold text-foreground"
        />
        <button
          type="button"
          aria-label={`Aumentar ${label.toLowerCase()}`}
          onClick={() => onChange(Math.min(max, value + 1))}
          disabled={value >= max}
          className="flex h-9 w-9 shrink-0 items-center justify-center rounded-md border border-border bg-background text-foreground transition-colors hover:bg-muted disabled:opacity-40"
        >
          <Plus className="h-4 w-4" />
        </button>
      </div>
      <p className="mt-2 text-xs text-muted-foreground">{hint}</p>
    </div>
  )
}

function Calculator({ plan, addons }: Pricing) {
  const [size, setSize] = useState<ClinicSize>({
    users: Math.max(1, plan.maxUsers),
    branches: Math.max(1, plan.maxBranches),
  })
  const [modules, setModules] = useState<Record<string, number>>({})
  const [cycle, setCycle] = useState<Cycle>('Monthly')

  const capacityAddons = useMemo(() => addons.filter((a) => a.category === 'capacity'), [addons])
  const featureAddons = useMemo(() => addons.filter((a) => a.category === 'feature'), [addons])

  const selectionMap = useMemo(() => {
    const next: Record<string, number> = { ...modules }
    for (const a of capacityAddons) {
      const wanted = a.resource === 'users' ? size.users : a.resource === 'branches' ? size.branches : 0
      const extra = extraFor(plan, a, wanted)
      if (extra > 0) next[a.code] = extra
    }
    return next
  }, [capacityAddons, modules, plan, size.branches, size.users])

  const selectionList: AddonSelectionItem[] = useMemo(
    () => Object.entries(selectionMap).filter(([, qty]) => qty > 0).map(([code, quantity]) => ({ code, quantity })),
    [selectionMap],
  )

  const localEstimate = useMemo(
    () => estimateQuoteLocally(plan, addons, selectionMap, cycle),
    [addons, cycle, plan, selectionMap],
  )

  const [serverQuote, setServerQuote] = useState<QuoteResult | null>(null)
  const [quoting, setQuoting] = useState(false)

  useEffect(() => {
    const controller = new AbortController()
    const timer = setTimeout(async () => {
      setQuoting(true)
      const q = await fetchQuote(plan.code, cycle, selectionList, controller.signal)
      if (!controller.signal.aborted) {
        if (q) setServerQuote(q)
        setQuoting(false)
      }
    }, 150)

    return () => {
      clearTimeout(timer)
      controller.abort()
    }
  }, [plan.code, cycle, selectionList])

  const activeQuote = serverQuote ?? localEstimate
  const yearlySavings =
    cycle === 'Yearly' ? Math.max(0, Math.round((activeQuote.monthly * 12 - activeQuote.periodTotal) * 100) / 100) : 0

  const selectedBundleCount = featureAddons.filter((f) => f.countsForBundle && (modules[f.code] ?? 0) > 0).length
  const remainingForDiscount = Math.max(0, plan.bundleMinAddons - selectedBundleCount)

  const applyPreset = (preset: (typeof PRESETS)[number]) => {
    setSize(preset.size)
    const nextModules: Record<string, number> = {}
    for (const f of featureAddons) {
      if (preset.modules.includes(f.code)) {
        nextModules[f.code] = f.pricingModel === 'Levels' ? (f.tiers[0]?.upTo ?? 1) : 1
      }
    }
    setModules(nextModules)
  }

  const usersAddon = capacityAddons.find((a) => a.resource === 'users')
  const branchesAddon = capacityAddons.find((a) => a.resource === 'branches')

  return (
    <div className="grid grid-cols-1 items-start gap-8 lg:grid-cols-[minmax(0,1fr)_360px]">
      <div className="space-y-10">
        {/* Paso 1: Capacidad */}
        <section>
          <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
            <div>
              <h2 className="text-lg font-semibold text-foreground">1. Tamaño de tu clínica</h2>
              <p className="text-sm text-muted-foreground">
                El plan base incluye {plan.maxUsers} usuarios y {plan.maxBranches}{' '}
                {plan.maxBranches === 1 ? 'sucursal' : 'sucursales'}.
              </p>
            </div>
            <div className="flex flex-wrap gap-2">
              {PRESETS.map((p) => (
                <button
                  key={p.label}
                  type="button"
                  onClick={() => applyPreset(p)}
                  className="rounded-full border border-border bg-card px-3 py-1 text-xs font-medium text-muted-foreground transition-colors hover:border-primary hover:text-foreground"
                >
                  {p.label}
                </button>
              ))}
            </div>
          </div>

          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <Stepper
              label="Usuarios activos"
              value={size.users}
              min={1}
              max={200}
              onChange={(users) => setSize((s) => ({ ...s, users }))}
              hint={
                usersAddon
                  ? `${plan.maxUsers} incluidos; adicionales en bloques de ${usersAddon.unitSize} (+${money(usersAddon.unitPrice, plan.currency)}/mes)`
                  : `${plan.maxUsers} incluidos en el plan base`
              }
            />
            <Stepper
              label="Sucursales"
              value={size.branches}
              min={1}
              max={branchesAddon?.maxQuantity ? plan.maxBranches + branchesAddon.maxQuantity : 50}
              onChange={(branches) => setSize((s) => ({ ...s, branches }))}
              hint={
                branchesAddon
                  ? `${plan.maxBranches} incluida; cada sede adicional +${money(branchesAddon.unitPrice, plan.currency)}/mes`
                  : `${plan.maxBranches} incluida en el plan base`
              }
            />
          </div>
        </section>

        {/* Paso 2: Módulos opcionales */}
        <section>
          <div className="mb-4 flex flex-wrap items-end justify-between gap-2">
            <div>
              <h2 className="text-lg font-semibold text-foreground">2. Suma solo los módulos que necesitas</h2>
              <p className="text-sm text-muted-foreground">
                Activa o quita módulos cuando tu operación cambie.
                {plan.bundleMinAddons > 0 && plan.bundleDiscountPercent > 0 && (
                  <>
                    {' '}
                    Con {plan.bundleMinAddons} o más módulos de funcionalidad, obtienes{' '}
                    <strong className="font-semibold text-success-strong">
                      {plan.bundleDiscountPercent} % de descuento
                    </strong>{' '}
                    en ellos.
                  </>
                )}
              </p>
            </div>
            {plan.bundleMinAddons > 0 && plan.bundleDiscountPercent > 0 && selectedBundleCount > 0 && (
              <span
                className={`rounded-full px-2.5 py-0.5 text-xs font-medium ${
                  remainingForDiscount === 0
                    ? 'bg-success-soft text-success-strong'
                    : 'bg-muted text-muted-foreground'
                }`}
              >
                {remainingForDiscount === 0
                  ? `Descuento de paquete (${plan.bundleDiscountPercent} %) aplicado`
                  : `Te ${remainingForDiscount === 1 ? 'falta 1 módulo' : `faltan ${remainingForDiscount} módulos`} para el ${plan.bundleDiscountPercent} % dcto.`}
              </span>
            )}
          </div>

          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
            {featureAddons.map((addon) => {
              const qty = modules[addon.code] ?? 0
              const enabled = qty > 0
              const levels =
                addon.pricingModel === 'Levels'
                  ? [...addon.tiers].sort((a, b) => (a.upTo ?? 0) - (b.upTo ?? 0))
                  : []

              const toggle = () => {
                setModules((prev) => {
                  const next = { ...prev }
                  if (enabled) delete next[addon.code]
                  else next[addon.code] = levels[0]?.upTo ?? 1
                  return next
                })
              }

              return (
                <div
                  key={addon.code}
                  className={`rounded-lg border p-4 transition-colors ${
                    enabled ? 'border-primary bg-primary/5' : 'border-border bg-card'
                  }`}
                >
                  <div className="flex items-start justify-between gap-3">
                    <div className="min-w-0">
                      <p className="text-sm font-semibold text-foreground">{addon.name}</p>
                      <p className="mt-1 text-xs leading-relaxed text-muted-foreground">{addon.description}</p>
                    </div>
                    <button
                      type="button"
                      role="switch"
                      aria-checked={enabled}
                      aria-label={addon.name}
                      onClick={toggle}
                      className={`relative inline-flex h-6 w-11 shrink-0 items-center rounded-full transition-colors ${
                        enabled ? 'bg-primary' : 'bg-input'
                      }`}
                    >
                      <span
                        className={`block h-5 w-5 rounded-full bg-background shadow-xs transition-transform ${
                          enabled ? 'translate-x-5' : 'translate-x-0.5'
                        }`}
                      />
                    </button>
                  </div>

                  {enabled && levels.length > 0 ? (
                    <div role="radiogroup" aria-label={`Nivel de ${addon.name}`} className="mt-3 flex flex-wrap gap-1.5">
                      {levels.map((tier) => (
                        <button
                          key={tier.upTo}
                          type="button"
                          role="radio"
                          aria-checked={qty === tier.upTo}
                          onClick={() => setModules((m) => ({ ...m, [addon.code]: tier.upTo! }))}
                          className={`rounded-md border px-2.5 py-1 text-xs font-medium ${
                            qty === tier.upTo
                              ? 'border-primary bg-primary text-primary-foreground'
                              : 'border-border bg-background text-muted-foreground hover:text-foreground'
                          }`}
                        >
                          {tier.upTo} {addon.unitLabel} · {money(tier.price, plan.currency)}
                        </button>
                      ))}
                    </div>
                  ) : (
                    <p className="mt-3 text-sm font-semibold text-foreground">
                      {levels.length > 0 ? 'Desde ' : ''}
                      {money(addonFromPrice(addon), plan.currency)}
                      <span className="font-normal text-muted-foreground">/mes</span>
                    </p>
                  )}
                </div>
              )
            })}
          </div>
        </section>

        {/* Siempre incluido */}
        <section className="rounded-lg border border-border bg-card p-5">
          <h2 className="text-base font-semibold text-foreground">Siempre incluido en el Plan {plan.name}</h2>
          <p className="mt-1 text-sm text-muted-foreground">
            La operación clínica y comercial diaria viene completa desde el inicio.
          </p>
          <ul className="mt-4 grid grid-cols-1 gap-2 sm:grid-cols-2">
            {BASE_INCLUDED_ITEMS.map((item) => (
              <li key={item} className="flex items-start gap-2 text-sm text-foreground">
                <Check className="mt-0.5 h-4 w-4 shrink-0 text-success" aria-hidden="true" />
                <span>{item}</span>
              </li>
            ))}
          </ul>
        </section>
      </div>

      {/* Resumen pegajoso */}
      <aside className="rounded-lg border border-border bg-card p-6 shadow-xs lg:sticky lg:top-24">
        <div className="mb-4 flex items-center justify-between gap-2">
          <div className="flex items-center gap-2">
            <h2 className="text-base font-semibold text-foreground">Tu cotización</h2>
            {quoting && <Loader2 className="h-3.5 w-3.5 animate-spin text-muted-foreground" aria-label="Actualizando" />}
          </div>
          <div role="radiogroup" aria-label="Ciclo de facturación" className="flex rounded-md border border-border bg-muted p-0.5">
            {(
              [
                { value: 'Monthly', label: 'Mensual' },
                { value: 'Yearly', label: 'Anual' },
              ] as const
            ).map((opt) => (
              <button
                key={opt.value}
                type="button"
                role="radio"
                aria-checked={cycle === opt.value}
                onClick={() => setCycle(opt.value)}
                className={`rounded-sm px-2.5 py-1 text-xs font-medium transition-colors ${
                  cycle === opt.value
                    ? 'bg-card text-foreground shadow-xs'
                    : 'text-muted-foreground hover:text-foreground'
                }`}
              >
                {opt.label}
              </button>
            ))}
          </div>
        </div>

        <ul className="space-y-2 text-sm">
          {activeQuote.lines.map((line) => (
            <li key={line.code} className="flex items-start justify-between gap-3">
              <span className="text-muted-foreground">
                <span className="text-foreground">{line.name}</span>
                {line.category === 'capacity' && line.quantity > 0 && (
                  <span className="block text-xs text-muted-foreground">
                    +{line.quantity} {line.unitLabel}
                  </span>
                )}
              </span>
              <span className="shrink-0 font-medium text-foreground">
                {money(line.monthly, activeQuote.currency)}
              </span>
            </li>
          ))}

          {activeQuote.bundleDiscount > 0 && (
            <li className="flex items-center justify-between gap-3 text-success-strong">
              <span>Descuento por paquete ({plan.bundleDiscountPercent} %)</span>
              <span className="font-medium">−{money(activeQuote.bundleDiscount, activeQuote.currency)}</span>
            </li>
          )}
        </ul>

        <div className="mt-4 border-t border-border pt-4">
          {cycle === 'Monthly' ? (
            <p className="flex items-baseline justify-between">
              <span className="text-sm text-muted-foreground">Total mensual</span>
              <span className="text-3xl font-bold text-foreground">
                {money(activeQuote.monthly, activeQuote.currency)}
              </span>
            </p>
          ) : (
            <div className="space-y-1">
              <p className="flex items-baseline justify-between">
                <span className="text-sm text-muted-foreground">Total anual</span>
                <span className="text-3xl font-bold text-foreground">
                  {money(activeQuote.periodTotal, activeQuote.currency)}
                </span>
              </p>
              <p className="text-right text-xs text-muted-foreground">
                Equivale a {money(activeQuote.monthly, activeQuote.currency)}/mes × {activeQuote.periodMonths} meses
              </p>
              {yearlySavings > 0 && (
                <p className="text-right text-xs font-medium text-success-strong">
                  Ahorras {money(yearlySavings, activeQuote.currency)} al año
                </p>
              )}
            </div>
          )}
        </div>

        <Link
          href="/registro"
          className="mt-5 block rounded-md bg-primary px-4 py-2.5 text-center text-sm font-medium text-primary-foreground transition-opacity hover:opacity-90"
        >
          Prueba gratis — {TRIAL_DAYS} días
        </Link>

        <p className="mt-3 text-center text-xs text-muted-foreground">
          Durante la prueba de {TRIAL_DAYS} días todos los módulos están activos, sin tarjeta.
        </p>
      </aside>
    </div>
  )
}

export default function PricingClient({ initialPricing }: { initialPricing: Pricing | null }) {
  const [pricing, setPricing] = useState<Pricing | null>(initialPricing)
  const [failed, setFailed] = useState(initialPricing === null)
  const [loading, setLoading] = useState(false)

  const load = useCallback(async () => {
    setLoading(true)
    const p = await fetchPricing('', { cache: 'no-store' })
    if (p) {
      setPricing(p)
      setFailed(false)
    } else {
      setFailed(true)
    }
    setLoading(false)
  }, [])

  useEffect(() => {
    if (initialPricing === null) {
      void load()
    }
  }, [initialPricing, load])

  if (!pricing) {
    return (
      <div
        role="alert"
        className="mx-auto max-w-xl rounded-lg border border-border bg-warning-soft p-6 text-center text-warning-strong"
      >
        <p className="text-sm font-medium">
          {loading && !failed ? (
            'Cargando catálogo de precios…'
          ) : (
            <>
              No pudimos cargar los precios en este momento. Intenta nuevamente o{' '}
              <Link href="/contacto" className="underline">
                contáctanos
              </Link>
              .
            </>
          )}
        </p>
        {failed && (
          <button
            type="button"
            onClick={load}
            disabled={loading}
            className="mt-4 inline-flex items-center gap-2 rounded-md bg-primary px-4 py-2 text-sm font-medium text-primary-foreground disabled:opacity-60"
          >
            <RefreshCw className={`h-4 w-4 ${loading ? 'animate-spin' : ''}`} />
            {loading ? 'Reintentando…' : 'Reintentar'}
          </button>
        )}
      </div>
    )
  }

  return <Calculator plan={pricing.plan} addons={pricing.addons} />
}
