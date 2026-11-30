import type { Metadata } from 'next'
import Link from 'next/link'
import { ArrowRight, Clock, Mail, MessageCircle } from 'lucide-react'
import { BRAND_NAME, CONTACT, TRIAL_DAYS } from '@/lib/site'

export const metadata: Metadata = {
  title: 'Contacto',
  description: `Comunícate con el equipo de ${BRAND_NAME} por correo electrónico o WhatsApp para consultas comerciales, demostraciones o soporte.`,
  alternates: { canonical: '/contacto' },
  openGraph: { url: '/contacto', title: `Contacto | ${BRAND_NAME}` },
}

export default function ContactoPage() {
  const whatsappUrl = `https://wa.me/${CONTACT.whatsappDigits}?text=${encodeURIComponent(
    `Hola, quiero información sobre ${BRAND_NAME} para mi clínica veterinaria.`,
  )}`

  return (
    <main>
      <section className="border-b border-border bg-sidebar/60 px-4 py-14 sm:px-6 lg:px-8">
        <div className="mx-auto max-w-4xl">
          <h1 className="text-3xl font-semibold tracking-tight text-foreground sm:text-4xl">Contacto</h1>
          <p className="mt-3 max-w-2xl text-base leading-relaxed text-muted-foreground">
            ¿Tienes dudas sobre los módulos, migración de datos o planes multi-sucursal? Escríbenos directamente por
            WhatsApp o correo electrónico.
          </p>
        </div>
      </section>

      <section className="px-4 py-12 sm:px-6 lg:px-8">
        <div className="mx-auto grid max-w-4xl grid-cols-1 gap-6 md:grid-cols-2">
          <div className="flex flex-col justify-between rounded-lg border border-border bg-card p-6 shadow-xs">
            <div>
              <span className="inline-flex h-10 w-10 items-center justify-center rounded-lg bg-success-soft text-success-strong">
                <MessageCircle className="h-5 w-5" aria-hidden="true" />
              </span>
              <h2 className="mt-4 text-lg font-semibold text-foreground">WhatsApp</h2>
              <p className="mt-1.5 text-sm leading-relaxed text-muted-foreground">
                Atención directa para consultas comerciales, coordinación de demostraciones y orientación inicial.
              </p>
              <p className="mt-4 font-mono text-base font-semibold text-foreground">{CONTACT.whatsappDisplay}</p>
            </div>
            <div className="mt-6">
              <a
                href={whatsappUrl}
                target="_blank"
                rel="noopener noreferrer"
                className="inline-flex w-full items-center justify-center gap-2 rounded-md bg-primary px-4 py-2.5 text-sm font-medium text-primary-foreground transition-opacity hover:opacity-90"
              >
                Escribir por WhatsApp
                <ArrowRight className="h-4 w-4" aria-hidden="true" />
              </a>
            </div>
          </div>

          <div className="flex flex-col justify-between rounded-lg border border-border bg-card p-6 shadow-xs">
            <div>
              <span className="inline-flex h-10 w-10 items-center justify-center rounded-lg bg-info-soft text-info-strong">
                <Mail className="h-5 w-5" aria-hidden="true" />
              </span>
              <h2 className="mt-4 text-lg font-semibold text-foreground">Correo electrónico</h2>
              <p className="mt-1.5 text-sm leading-relaxed text-muted-foreground">
                Para cotizaciones formales, facturación empresarial, soporte técnico o solicitudes de privacidad.
              </p>
              <p className="mt-4 font-mono text-base font-semibold text-foreground">{CONTACT.email}</p>
            </div>
            <div className="mt-6">
              <a
                href={`mailto:${CONTACT.email}?subject=${encodeURIComponent(`Consulta sobre ${BRAND_NAME}`)}`}
                className="inline-flex w-full items-center justify-center gap-2 rounded-md border border-border bg-background px-4 py-2.5 text-sm font-medium text-foreground transition-colors hover:bg-muted"
              >
                Enviar correo
                <ArrowRight className="h-4 w-4" aria-hidden="true" />
              </a>
            </div>
          </div>
        </div>

        <div className="mx-auto mt-8 max-w-4xl rounded-lg border border-border bg-card p-6">
          <div className="flex flex-col items-start justify-between gap-4 sm:flex-row sm:items-center">
            <div className="flex items-start gap-3">
              <Clock className="mt-0.5 h-5 w-5 shrink-0 text-muted-foreground" aria-hidden="true" />
              <div>
                <h2 className="text-sm font-semibold text-foreground">Horario de atención</h2>
                <p className="mt-0.5 text-sm text-muted-foreground">{CONTACT.schedule}</p>
              </div>
            </div>
            <Link
              href="/registro"
              className="inline-flex items-center gap-2 rounded-md border border-border bg-background px-4 py-2 text-sm font-medium text-foreground transition-colors hover:bg-muted"
            >
              O prueba gratis {TRIAL_DAYS} días ahora
              <ArrowRight className="h-4 w-4" aria-hidden="true" />
            </Link>
          </div>
        </div>
      </section>
    </main>
  )
}
