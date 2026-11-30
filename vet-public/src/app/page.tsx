import type { Metadata } from 'next'
import Link from 'next/link'
import {
  ArrowRight,
  Building2,
  CalendarDays,
  Check,
  Clock,
  FileHeart,
  Layers,
  ShieldCheck,
  ShoppingCart,
  Stethoscope,
  Wallet,
} from 'lucide-react'
import DashboardMock from '@/components/DashboardMock'
import PlanCard from '@/components/PlanCard'
import { QUICK_OVERVIEW_MODULES } from '@/lib/features'
import { getPricing, money } from '@/lib/plans'
import { BRAND_NAME, SITE_URL, TRIAL_DAYS } from '@/lib/site'

export const metadata: Metadata = {
  title: { absolute: `${BRAND_NAME} — Sistema en la nube para clínicas veterinarias del Perú` },
  description:
    'Agenda, historia clínica, consultorio, ventas, caja, inventario, finanzas y portal del cliente en un solo sistema. Suma laboratorio, hospitalización, peluquería o veterinaria de campo solo si los usas. Prueba gratis 14 días.',
  alternates: { canonical: '/' },
  openGraph: {
    url: '/',
    title: `${BRAND_NAME} — Sistema en la nube para clínicas veterinarias del Perú`,
  },
}

const DAILY_FLOW = [
  {
    icon: CalendarDays,
    title: 'Agenda y recepción',
    desc: 'Programas citas, recibes a la mascota y llevas la cola de atención del día.',
  },
  {
    icon: Stethoscope,
    title: 'Atención clínica',
    desc: 'Registras diagnóstico, receta, exámenes o internamiento directo en su historia.',
  },
  {
    icon: ShoppingCart,
    title: 'Venta y caja',
    desc: 'Los servicios e insumos pasan al punto de venta y cierras caja por turno.',
  },
  {
    icon: FileHeart,
    title: 'Portal del cliente',
    desc: 'El propietario consulta el historial de su mascota desde la web de tu clínica.',
  },
]

const VALUE_PILLARS = [
  {
    icon: Stethoscope,
    title: 'Clínica y comercio conectados',
    desc: 'Lo que el veterinario aplica en consultorio, laboratorio, peluquería o quirófano descuenta inventario y queda listo para cobrar en caja.',
  },
  {
    icon: Layers,
    title: 'Pagas solo lo que tu clínica usa',
    desc: 'Un plan base con la operación completa y módulos opcionales (hospitalización, laboratorio, peluquería, campo, reportes, citas en línea) solo si los necesitas.',
  },
  {
    icon: Building2,
    title: 'Listo para una o varias sucursales',
    desc: 'Gestiona stock, caja, jaulas y personal por sede, con una sola cuenta consolidada para administración y gerencia.',
  },
  {
    icon: ShieldCheck,
    title: 'Espacio aislado y roles claros',
    desc: 'Cada clínica tiene su propia dirección y base aislada, con 9 roles pensados para recepción, veterinarios, caja, almacén, peluquería y gerencia.',
  },
  {
    icon: FileHeart,
    title: 'Portal propio para tus clientes',
    desc: 'Tus clientes consultan el historial clínico de sus mascotas con su documento de identidad y pueden solicitar citas en línea si activas el módulo.',
  },
  {
    icon: Wallet,
    title: 'Control real de caja y finanzas',
    desc: 'Apertura y corte de caja por turno, cuentas de tesorería, compras a proveedores y seguimiento de cuentas por pagar.',
  },
]

export default async function HomePage() {
  const pricing = await getPricing()
  const basePrice = money(pricing.plan.monthlyPrice, pricing.plan.currency)

  const jsonLd = {
    '@context': 'https://schema.org',
    '@graph': [
      {
        '@type': 'Organization',
        name: 'Gaedet',
        url: SITE_URL,
        areaServed: 'PE',
      },
      {
        '@type': 'SoftwareApplication',
        name: BRAND_NAME,
        applicationCategory: 'BusinessApplication',
        operatingSystem: 'Web',
        description: 'Sistema de gestión clínica y administrativa en la nube para clínicas veterinarias del Perú.',
        url: SITE_URL,
        inLanguage: 'es-PE',
        offers: {
          '@type': 'Offer',
          price: pricing.plan.monthlyPrice,
          priceCurrency: pricing.plan.currency,
        },
      },
    ],
  }

  return (
    <main>
      <script type="application/ld+json" dangerouslySetInnerHTML={{ __html: JSON.stringify(jsonLd) }} />

      {/* Hero */}
      <section className="border-b border-border bg-sidebar/60 px-4 py-14 sm:px-6 md:py-20 lg:px-8">
        <div className="mx-auto grid max-w-screen-2xl items-center gap-12 lg:grid-cols-2">
          <div className="space-y-6">
            <div className="flex flex-wrap gap-2">
              <span className="rounded-full bg-success-soft px-3 py-1 text-xs font-medium text-success-strong">
                Plan base desde {basePrice}/mes
              </span>
              <span className="rounded-full bg-info-soft px-3 py-1 text-xs font-medium text-info-strong">
                Precios en soles · Perú
              </span>
            </div>

            <h1 className="text-3xl font-semibold tracking-tight text-foreground sm:text-4xl lg:text-5xl">
              Tu clínica veterinaria en orden, de la agenda al cierre de caja
            </h1>

            <p className="max-w-xl text-base leading-relaxed text-muted-foreground sm:text-lg">
              Centraliza historia clínica, consultorio, ventas, caja, inventario, finanzas y el portal de tus
              clientes en un sistema sobrio y rápido en la nube. Agrega módulos especializados solo cuando tu clínica
              los necesite.
            </p>

            <div className="flex flex-col gap-3 sm:flex-row">
              <Link
                href="/registro"
                className="inline-flex items-center justify-center gap-2 rounded-md bg-primary px-6 py-3 text-sm font-medium text-primary-foreground transition-opacity hover:opacity-90"
              >
                Prueba gratis {TRIAL_DAYS} días
                <ArrowRight className="h-4 w-4" aria-hidden="true" />
              </Link>
              <Link
                href="/precios"
                className="inline-flex items-center justify-center rounded-md border border-border bg-card px-6 py-3 text-sm font-medium text-foreground transition-colors hover:bg-muted"
              >
                Calcular mi precio
              </Link>
            </div>

            <ul className="flex flex-wrap gap-x-5 gap-y-2 text-xs text-muted-foreground">
              <li className="inline-flex items-center gap-1.5">
                <Check className="h-3.5 w-3.5 text-success" aria-hidden="true" />
                Sin tarjeta de crédito
              </li>
              <li className="inline-flex items-center gap-1.5">
                <Check className="h-3.5 w-3.5 text-success" aria-hidden="true" />
                Todos los módulos activos durante la prueba
              </li>
              <li className="inline-flex items-center gap-1.5">
                <Check className="h-3.5 w-3.5 text-success" aria-hidden="true" />
                Listo en minutos
              </li>
            </ul>
          </div>

          <DashboardMock />
        </div>
      </section>

      {/* Flujo diario */}
      <section className="px-4 py-16 sm:px-6 lg:px-8">
        <div className="mx-auto max-w-screen-2xl">
          <div className="mb-10 max-w-2xl">
            <h2 className="text-2xl font-semibold tracking-tight text-foreground">
              Un día en tu clínica, sin duplicar trabajo
            </h2>
            <p className="mt-2 text-sm text-muted-foreground">
              Cada área registra su parte y el resto del equipo ve la información actualizada al instante.
            </p>
          </div>

          <ol className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
            {DAILY_FLOW.map(({ icon: Icon, title, desc }, idx) => (
              <li key={title} className="rounded-lg border border-border bg-card p-5 shadow-xs">
                <div className="mb-3 flex items-center justify-between">
                  <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-primary/15 text-primary">
                    <Icon className="h-4 w-4" aria-hidden="true" />
                  </span>
                  <span className="font-mono text-xs text-muted-foreground">0{idx + 1}</span>
                </div>
                <h3 className="text-base font-semibold text-foreground">{title}</h3>
                <p className="mt-1.5 text-sm leading-relaxed text-muted-foreground">{desc}</p>
              </li>
            ))}
          </ol>
        </div>
      </section>

      {/* Propuesta de valor */}
      <section className="border-y border-border bg-muted/40 px-4 py-16 sm:px-6 lg:px-8">
        <div className="mx-auto max-w-screen-2xl">
          <div className="mb-10 max-w-2xl">
            <h2 className="text-2xl font-semibold tracking-tight text-foreground">
              Diseñado para la operación veterinaria real
            </h2>
            <p className="mt-2 text-sm text-muted-foreground">
              Un sistema pensado para consultorios independientes, clínicas con hospitalización y redes multi-sede.
            </p>
          </div>

          <div className="grid grid-cols-1 gap-4 md:grid-cols-2 lg:grid-cols-3">
            {VALUE_PILLARS.map(({ icon: Icon, title, desc }) => (
              <div key={title} className="rounded-lg border border-border bg-card p-5 shadow-xs">
                <span className="mb-3 inline-flex h-9 w-9 items-center justify-center rounded-lg bg-secondary text-secondary-foreground">
                  <Icon className="h-4 w-4" aria-hidden="true" />
                </span>
                <h3 className="text-base font-semibold text-foreground">{title}</h3>
                <p className="mt-1.5 text-sm leading-relaxed text-muted-foreground">{desc}</p>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* Módulos */}
      <section className="px-4 py-16 sm:px-6 lg:px-8">
        <div className="mx-auto max-w-screen-2xl">
          <div className="mb-10 flex flex-wrap items-end justify-between gap-4">
            <div className="max-w-2xl">
              <h2 className="text-2xl font-semibold tracking-tight text-foreground">Todo lo que ofrece Gaedet Vet</h2>
              <p className="mt-2 text-sm text-muted-foreground">
                Lo esencial viene incluido en el plan base; los módulos especializados se activan a medida.
              </p>
            </div>
            <Link
              href="/funcionalidades"
              className="inline-flex items-center gap-1.5 text-sm font-medium text-primary hover:underline"
            >
              Ver detalle de funcionalidades
              <ArrowRight className="h-4 w-4" aria-hidden="true" />
            </Link>
          </div>

          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-3">
            {QUICK_OVERVIEW_MODULES.map(({ icon: Icon, title, desc, isAddon }) => (
              <div key={title} className="flex items-start gap-3 rounded-lg border border-border bg-card p-4">
                <span className="mt-0.5 flex h-8 w-8 shrink-0 items-center justify-center rounded-md bg-muted text-foreground">
                  <Icon className="h-4 w-4" aria-hidden="true" />
                </span>
                <div className="min-w-0 flex-1">
                  <div className="flex flex-wrap items-center gap-2">
                    <h3 className="text-sm font-semibold text-foreground">{title}</h3>
                    <span
                      className={`rounded-full px-2 py-0.5 text-[11px] font-medium ${
                        isAddon
                          ? 'bg-info-soft text-info-strong'
                          : 'bg-success-soft text-success-strong'
                      }`}
                    >
                      {isAddon ? 'Módulo extra' : 'Plan base'}
                    </span>
                  </div>
                  <p className="mt-1 text-xs leading-relaxed text-muted-foreground">{desc}</p>
                </div>
              </div>
            ))}
          </div>
        </div>
      </section>

      {/* Resumen de precios */}
      <section className="border-t border-border bg-muted/40 px-4 py-16 sm:px-6 lg:px-8">
        <div className="mx-auto max-w-screen-2xl">
          <div className="mb-10 max-w-2xl">
            <h2 className="text-2xl font-semibold tracking-tight text-foreground">
              Precios claros y modulares en soles
            </h2>
            <p className="mt-2 text-sm text-muted-foreground">
              Comienza con el plan base y agrega capacidad o módulos solo cuando los necesites.
            </p>
          </div>

          <PlanCard pricing={pricing} />
        </div>
      </section>

      {/* CTA final */}
      <section className="border-t border-border bg-sidebar px-4 py-16 sm:px-6 lg:px-8">
        <div className="mx-auto max-w-2xl text-center">
          <h2 className="text-2xl font-semibold tracking-tight text-foreground sm:text-3xl">
            Pruébalo en tu propia clínica
          </h2>
          <p className="mt-3 text-sm leading-relaxed text-muted-foreground sm:text-base">
            Crea tu cuenta en pocos minutos y prueba todas las herramientas de {BRAND_NAME} durante {TRIAL_DAYS} días
            sin compromiso.
          </p>
          <div className="mt-6 flex flex-col items-center justify-center gap-3 sm:flex-row">
            <Link
              href="/registro"
              className="inline-flex items-center justify-center gap-2 rounded-md bg-primary px-6 py-3 text-sm font-medium text-primary-foreground transition-opacity hover:opacity-90"
            >
              Crear cuenta gratis
              <ArrowRight className="h-4 w-4" aria-hidden="true" />
            </Link>
            <Link
              href="/contacto"
              className="inline-flex items-center justify-center rounded-md border border-border bg-card px-6 py-3 text-sm font-medium text-foreground transition-colors hover:bg-muted"
            >
              Hablar con nuestro equipo
            </Link>
          </div>
          <p className="mt-4 inline-flex items-center gap-1.5 text-xs text-muted-foreground">
            <Clock className="h-3.5 w-3.5" aria-hidden="true" />
            Sin tarjeta · Plan base desde {basePrice}/mes después de la prueba
          </p>
        </div>
      </section>
    </main>
  )
}
