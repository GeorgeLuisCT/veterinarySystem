import type { Metadata } from 'next'
import SignupForm from '@/components/SignupForm'
import { BRAND_NAME, TRIAL_DAYS } from '@/lib/site'

export const metadata: Metadata = {
  title: 'Crear cuenta gratis',
  description: `Registra tu clínica veterinaria en ${BRAND_NAME} y obtén ${TRIAL_DAYS} días de prueba gratis con todos los módulos habilitados, sin tarjeta de crédito.`,
  alternates: { canonical: '/registro' },
  openGraph: { url: '/registro', title: `Crear cuenta gratis | ${BRAND_NAME}` },
}

export default function RegistroPage() {
  return (
    <main className="px-4 py-12 sm:px-6 lg:px-8">
      <div className="mx-auto mb-8 max-w-xl text-center">
        <span className="inline-block rounded-full bg-success-soft px-3 py-1 text-xs font-medium text-success-strong">
          Prueba gratis de {TRIAL_DAYS} días · Sin tarjeta
        </span>
        <h1 className="mt-3 text-3xl font-semibold tracking-tight text-foreground">
          Crea el espacio de tu clínica
        </h1>
        <p className="mt-2 text-sm leading-relaxed text-muted-foreground">
          En menos de un minuto tendrás tu propia dirección web, tu primera sucursal y tu cuenta de administrador lista
          para trabajar.
        </p>
      </div>

      <SignupForm />
    </main>
  )
}
