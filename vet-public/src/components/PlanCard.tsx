import Link from 'next/link'
import { Check, Layers } from 'lucide-react'
import { BASE_INCLUDED_ITEMS, addonFromPrice, money, type Pricing } from '@/lib/plans'
import { TRIAL_DAYS } from '@/lib/site'

export default function PlanCard({ pricing }: { pricing: Pricing }) {
  const { plan, addons } = pricing
  const featureAddons = addons.filter((a) => a.category === 'feature')
  const capacityAddons = addons.filter((a) => a.category === 'capacity')

  return (
    <div className="grid grid-cols-1 gap-6 lg:grid-cols-2">
      {/* Plan base */}
      <div className="flex flex-col justify-between rounded-lg border border-border bg-card p-6 shadow-xs">
        <div>
          <div className="flex items-center justify-between gap-2">
            <span className="rounded-full bg-success-soft px-2.5 py-0.5 text-xs font-medium text-success-strong">
              Plan base
            </span>
            <span className="text-xs text-muted-foreground">
              Anual: pagas {plan.yearlyMonths} meses y usas 12
            </span>
          </div>

          <h3 className="mt-3 text-xl font-semibold text-foreground">Plan {plan.name}</h3>
          <p className="mt-1 text-sm text-muted-foreground">
            Incluye {plan.maxUsers} usuarios activos y {plan.maxBranches}{' '}
            {plan.maxBranches === 1 ? 'sucursal' : 'sucursales'}.
          </p>

          <p className="mt-5 flex items-baseline gap-1.5">
            <span className="text-3xl font-bold text-foreground">
              {money(plan.monthlyPrice, plan.currency)}
            </span>
            <span className="text-sm text-muted-foreground">/mes</span>
          </p>

          <ul className="mt-6 space-y-2 text-sm text-foreground">
            {BASE_INCLUDED_ITEMS.map((item) => (
              <li key={item} className="flex items-start gap-2">
                <Check className="mt-0.5 h-4 w-4 shrink-0 text-success" aria-hidden="true" />
                <span>{item}</span>
              </li>
            ))}
          </ul>
        </div>

        <div className="mt-6 pt-4">
          <Link
            href="/registro"
            className="block rounded-md bg-primary px-4 py-2.5 text-center text-sm font-medium text-primary-foreground transition-opacity hover:opacity-90"
          >
            Empezar prueba gratis de {TRIAL_DAYS} días
          </Link>
        </div>
      </div>

      {/* Módulos extra */}
      <div className="flex flex-col justify-between rounded-lg border border-border bg-card p-6 shadow-xs">
        <div>
          <div className="flex items-center justify-between gap-2">
            <span className="inline-flex items-center gap-1.5 rounded-full bg-info-soft px-2.5 py-0.5 text-xs font-medium text-info-strong">
              <Layers className="h-3.5 w-3.5" aria-hidden="true" />
              Módulos extra
            </span>
            {plan.bundleMinAddons > 0 && plan.bundleDiscountPercent > 0 && (
              <span className="text-xs font-medium text-success-strong">
                {plan.bundleDiscountPercent} % dcto. con {plan.bundleMinAddons}+ módulos
              </span>
            )}
          </div>

          <h3 className="mt-3 text-xl font-semibold text-foreground">Solo si tu clínica los usa</h3>
          <p className="mt-1 text-sm text-muted-foreground">
            Actívalos o quítalos cuando quieras. Si creces, suma usuarios o sucursales por separado.
          </p>

          <ul className="mt-5 divide-y divide-border text-sm">
            {featureAddons.map((a) => (
              <li key={a.code} className="flex items-center justify-between gap-3 py-2.5">
                <span className="font-medium text-foreground">{a.name}</span>
                <span className="shrink-0 text-muted-foreground">
                  +{money(addonFromPrice(a), plan.currency)}/mes
                </span>
              </li>
            ))}
          </ul>

          {capacityAddons.length > 0 && (
            <div className="mt-4 rounded-lg border border-border bg-muted/50 p-3 text-xs text-muted-foreground">
              <p className="font-medium text-foreground">Capacidad adicional</p>
              <ul className="mt-1.5 space-y-1">
                {capacityAddons.map((a) => (
                  <li key={a.code} className="flex justify-between gap-2">
                    <span>
                      {a.name} ({a.unitSize > 1 ? `bloques de ${a.unitSize}` : 'por unidad'})
                    </span>
                    <span className="font-medium text-foreground">
                      +{money(a.unitPrice, plan.currency)}/mes
                    </span>
                  </li>
                ))}
              </ul>
            </div>
          )}
        </div>

        <div className="mt-6 pt-4">
          <Link
            href="/precios"
            className="block rounded-md border border-border bg-background px-4 py-2.5 text-center text-sm font-medium text-foreground transition-colors hover:bg-muted"
          >
            Calcular el precio de mi clínica
          </Link>
        </div>
      </div>
    </div>
  )
}
