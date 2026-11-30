import type { Metadata } from 'next'
import Link from 'next/link'
import { ArrowRight } from 'lucide-react'
import PricingClient from '@/components/PricingClient'
import { fetchPricing } from '@/lib/plans'
import { BRAND_NAME, TRIAL_DAYS } from '@/lib/site'

export const metadata: Metadata = {
  title: 'Precios',
  description:
    'Calcula el precio mensual o anual de Gaedet Vet en soles: plan base con lo esencial, usuarios y sucursales adicionales y módulos opcionales. Prueba gratis 14 días, sin tarjeta.',
  alternates: { canonical: '/precios' },
  openGraph: { url: '/precios', title: `Precios | ${BRAND_NAME}` },
}

const FAQ = [
  {
    q: '¿Por qué un plan base más módulos en lugar de planes cerrados?',
    a: 'Cada clínica veterinaria trabaja distinto: un consultorio no tiene por qué pagar hospitalización ni veterinaria de campo si no los ofrece. Empiezas con el plan base y sumas únicamente los módulos y la capacidad que necesitas.',
  },
  {
    q: '¿Necesito tarjeta de crédito para la prueba gratuita?',
    a: `No. La prueba gratis dura ${TRIAL_DAYS} días y trae todos los módulos habilitados para que evalúes el sistema completo. Al terminar, eliges tu configuración o la cuenta se pausa conservando tus datos.`,
  },
  {
    q: '¿Cómo funciona el descuento por paquete y el pago anual?',
    a: 'Al combinar 3 o más módulos de funcionalidad obtienes automáticamente un descuento sobre esos módulos. Además, al elegir ciclo anual pagas menos meses que los 12 de uso. La calculadora muestra el desglose exacto.',
  },
  {
    q: '¿Puedo agregar o quitar módulos más adelante?',
    a: 'Sí, en cualquier momento desde la administración de tu clínica. Si agregas un módulo a mitad de período se calcula el prorrateo por los días restantes; si lo quitas, sigue activo hasta finalizar el ciclo y nunca pierdes la información ya registrada.',
  },
  {
    q: '¿Qué sucede si mi clínica crece y necesito más usuarios o sedes?',
    a: 'Puedes sumar bloques de usuarios activos o nuevas sucursales desde tu suscripción sin cambiar de plan ni migrar tus datos.',
  },
  {
    q: '¿Los precios están en soles?',
    a: 'Sí, todos los precios están expresados en soles peruanos (PEN). Si requieres pago por transferencia o facturación coordinada, puedes escribirnos desde la sección de contacto.',
  },
]

export default async function PreciosPage() {
  const pricing = await fetchPricing()

  return (
    <main>
      <section className="border-b border-border bg-sidebar/60 px-4 py-14 sm:px-6 lg:px-8">
        <div className="mx-auto max-w-4xl">
          <h1 className="text-3xl font-semibold tracking-tight text-foreground sm:text-4xl">
            Calcula el precio para tu clínica
          </h1>
          <p className="mt-3 max-w-2xl text-base leading-relaxed text-muted-foreground">
            Un plan base con la operación completa y módulos extra solo cuando los uses. Todos los montos se calculan
            en soles (PEN).
          </p>
        </div>
      </section>

      <section className="px-4 py-12 sm:px-6 lg:px-8">
        <div className="mx-auto max-w-screen-2xl">
          <PricingClient initialPricing={pricing} />

          <div className="mx-auto mt-20 max-w-3xl">
            <h2 className="mb-6 text-center text-2xl font-semibold tracking-tight text-foreground">
              Preguntas frecuentes
            </h2>
            <div className="space-y-3">
              {FAQ.map(({ q, a }) => (
                <details
                  key={q}
                  className="group rounded-lg border border-border bg-card p-5 open:bg-muted/40"
                >
                  <summary className="flex cursor-pointer list-none items-center justify-between gap-4 text-sm font-semibold text-foreground">
                    <span>{q}</span>
                    <span
                      aria-hidden="true"
                      className="text-lg leading-none text-muted-foreground transition-transform group-open:rotate-45"
                    >
                      +
                    </span>
                  </summary>
                  <p className="mt-3 text-sm leading-relaxed text-muted-foreground">{a}</p>
                </details>
              ))}
            </div>
          </div>

          <div className="mt-14 text-center">
            <Link
              href="/registro"
              className="inline-flex items-center gap-2 rounded-md bg-primary px-6 py-3 text-sm font-medium text-primary-foreground transition-opacity hover:opacity-90"
            >
              Empieza tu prueba gratis de {TRIAL_DAYS} días
              <ArrowRight className="h-4 w-4" aria-hidden="true" />
            </Link>
          </div>
        </div>
      </section>
    </main>
  )
}
