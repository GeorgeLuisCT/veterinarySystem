import type { Metadata } from 'next'
import Link from 'next/link'
import { ArrowRight, Check, Info } from 'lucide-react'
import TierBadge from '@/components/TierBadge'
import { FEATURE_GROUPS } from '@/lib/features'
import { getPricing, money } from '@/lib/plans'
import { BRAND_NAME, TRIAL_DAYS } from '@/lib/site'

export const metadata: Metadata = {
  title: 'Funcionalidades',
  description:
    'Agenda y recordatorios, historia clínica, consultorio, ventas y caja, inventario, finanzas, portal del cliente y multi-sucursal. Módulos opcionales: laboratorio, hospitalización y quirófano, peluquería, veterinaria de campo, reportes avanzados y citas en línea.',
  alternates: { canonical: '/funcionalidades' },
  openGraph: { url: '/funcionalidades', title: `Funcionalidades | ${BRAND_NAME}` },
}

export default async function FuncionalidadesPage() {
  const pricing = await getPricing()

  return (
    <main>
      <section className="border-b border-border bg-sidebar/60 px-4 py-14 sm:px-6 lg:px-8">
        <div className="mx-auto max-w-4xl">
          <h1 className="text-3xl font-semibold tracking-tight text-foreground sm:text-4xl">
            Funcionalidades de {BRAND_NAME}
          </h1>
          <p className="mt-3 max-w-2xl text-base leading-relaxed text-muted-foreground">
            Todo lo que ya está operativo hoy en el sistema. El plan base incluye la gestión diaria completa; los
            módulos opcionales están marcados claramente y se contratan solo si tu clínica los usa.
          </p>
          <ul className="mt-6 flex flex-wrap gap-2">
            {FEATURE_GROUPS.map((group) => (
              <li key={group.id}>
                <a
                  href={`#${group.id}`}
                  className="inline-block rounded-full border border-border bg-card px-3 py-1 text-xs font-medium text-foreground transition-colors hover:border-primary"
                >
                  {group.title}
                </a>
              </li>
            ))}
          </ul>
        </div>
      </section>

      <div className="mx-auto max-w-screen-2xl px-4 py-12 sm:px-6 lg:grid lg:grid-cols-[240px_minmax(0,1fr)] lg:gap-12 lg:px-8">
        <nav aria-label="Índice de funcionalidades" className="hidden lg:block">
          <div className="sticky top-24 space-y-5 text-sm">
            {FEATURE_GROUPS.map((group) => (
              <div key={group.id}>
                <a
                  href={`#${group.id}`}
                  className="mb-1.5 block px-2 text-xs font-semibold uppercase tracking-wide text-muted-foreground hover:text-foreground"
                >
                  {group.title}
                </a>
                <ul className="space-y-0.5">
                  {group.features.map((f) => (
                    <li key={f.id}>
                      <a
                        href={`#${f.id}`}
                        className="block rounded-md px-2 py-1.5 text-sm text-muted-foreground transition-colors hover:bg-muted hover:text-foreground"
                      >
                        {f.title}
                      </a>
                    </li>
                  ))}
                </ul>
              </div>
            ))}
          </div>
        </nav>

        <div className="space-y-16">
          {FEATURE_GROUPS.map((group) => (
            <section key={group.id} id={group.id} className="scroll-mt-24">
              <div className="mb-6 border-b border-border pb-4">
                <h2 className="text-2xl font-semibold tracking-tight text-foreground">{group.title}</h2>
                <p className="mt-1 text-sm text-muted-foreground">{group.description}</p>
              </div>

              <div className="space-y-6">
                {group.features.map((feature) => {
                  const Icon = feature.icon
                  return (
                    <article
                      key={feature.id}
                      id={feature.id}
                      className="scroll-mt-24 rounded-lg border border-border bg-card p-6 shadow-xs"
                    >
                      <div className="mb-3 flex flex-wrap items-center gap-3">
                        <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-primary/15 text-primary">
                          <Icon className="h-4 w-4" aria-hidden="true" />
                        </span>
                        <h3 className="text-lg font-semibold text-foreground">{feature.title}</h3>
                        <TierBadge feature={feature} pricing={pricing} />
                      </div>

                      {feature.paragraphs.map((p) => (
                        <p key={p} className="mb-3 text-sm leading-relaxed text-muted-foreground">
                          {p}
                        </p>
                      ))}

                      <ul className="mt-4 grid grid-cols-1 gap-2 sm:grid-cols-2">
                        {feature.capabilities.map((cap) => (
                          <li key={cap} className="flex items-start gap-2 text-sm text-foreground">
                            <Check className="mt-0.5 h-4 w-4 shrink-0 text-success" aria-hidden="true" />
                            <span>{cap}</span>
                          </li>
                        ))}
                      </ul>

                      {feature.note && (
                        <p className="mt-4 flex items-start gap-2 rounded-md border border-border bg-muted/60 px-3 py-2 text-xs text-muted-foreground">
                          <Info className="mt-0.5 h-3.5 w-3.5 shrink-0 text-info" aria-hidden="true" />
                          <span>{feature.note}</span>
                        </p>
                      )}
                    </article>
                  )
                })}
              </div>
            </section>
          ))}
        </div>
      </div>

      <section className="border-t border-border bg-sidebar px-4 py-14 sm:px-6 lg:px-8">
        <div className="mx-auto max-w-3xl text-center">
          <h2 className="text-2xl font-semibold tracking-tight text-foreground">
            Prueba todos los módulos gratis por {TRIAL_DAYS} días
          </h2>
          <p className="mt-2 text-sm text-muted-foreground">
            Durante la prueba tienes acceso a todas las herramientas. Al finalizar eliges solo lo que tu clínica usa,
            desde {money(pricing.plan.monthlyPrice, pricing.plan.currency)}/mes.
          </p>
          <div className="mt-6 flex flex-col items-center justify-center gap-3 sm:flex-row">
            <Link
              href="/registro"
              className="inline-flex items-center gap-2 rounded-md bg-primary px-6 py-2.5 text-sm font-medium text-primary-foreground transition-opacity hover:opacity-90"
            >
              Crear cuenta gratis
              <ArrowRight className="h-4 w-4" aria-hidden="true" />
            </Link>
            <Link
              href="/precios"
              className="inline-flex items-center rounded-md border border-border bg-card px-6 py-2.5 text-sm font-medium text-foreground transition-colors hover:bg-muted"
            >
              Ir a la calculadora de precios
            </Link>
          </div>
        </div>
      </section>
    </main>
  )
}
