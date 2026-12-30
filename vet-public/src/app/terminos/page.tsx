import type { Metadata } from 'next'
import { AlertTriangle } from 'lucide-react'
import { BRAND_NAME, CONTACT, TRIAL_DAYS } from '@/lib/site'

export const metadata: Metadata = {
  title: 'Términos de servicio',
  description: `Términos y condiciones base de uso del servicio ${BRAND_NAME}: cuentas, prueba gratis, planes modulares, cancelación y responsabilidad.`,
  alternates: { canonical: '/terminos' },
  openGraph: { url: '/terminos', title: `Términos de servicio | ${BRAND_NAME}` },
}

const SECTIONS = [
  {
    title: '1. Descripción del servicio',
    content: `${BRAND_NAME} es una plataforma de software como servicio (SaaS) en la nube orientada a clínicas y consultorios veterinarios para la gestión de agenda, historia clínica, consultorio, ventas, caja, inventario, finanzas, portal del cliente y módulos especializados opcionales.`,
  },
  {
    title: '2. Registro y responsabilidad sobre la cuenta',
    content:
      'Cada clínica registrada opera en un entorno lógico aislado con su propia dirección de acceso. El titular de la cuenta es responsable de la veracidad de los datos ingresados, de la asignación de roles a su personal y de mantener la confidencialidad de las credenciales de acceso.',
  },
  {
    title: '3. Prueba gratuita, planes y facturación',
    content: `Las cuentas nuevas inician con una prueba gratuita de ${TRIAL_DAYS} días con los módulos habilitados para evaluación, sin necesidad de tarjeta. Al finalizar la prueba, la clínica podrá activar el plan base y los módulos o capacidad adicional que necesite en ciclo mensual o anual. Los precios están expresados en soles peruanos (PEN). Las altas de módulos durante un período vigente se prorratean por los días restantes; las bajas se aplican al concluir el ciclo pagado.`,
  },
  {
    title: '4. Cancelación y conservación de datos',
    content:
      'La clínica puede cancelar la renovación de su suscripción en cualquier momento desde la administración de su cuenta. El servicio permanece activo hasta el término del período ya abonado. Los datos clínicos y comerciales son de propiedad de la clínica y se conservan por un plazo razonable tras la finalización para facilitar su exportación o reactivación.',
  },
  {
    title: '5. Uso aceptable y alcance médico',
    content: `${BRAND_NAME} es una herramienta de apoyo administrativo y registro clínico. Las decisiones médicas, diagnósticos, prescripciones y el cumplimiento de normativas sanitarias o tributarias corresponden exclusivamente a los médicos veterinarios y administradores de cada clínica.`,
  },
  {
    title: '6. Propiedad intelectual',
    content: `El software, diseño, código fuente y marca ${BRAND_NAME} pertenecen a Gaedet. Los registros de clientes, pacientes, historiales clínicos y operaciones ingresadas pertenecen a cada clínica usuaria, que autoriza su alojamiento y procesamiento únicamente para prestar el servicio.`,
  },
  {
    title: '7. Limitación de responsabilidad',
    content:
      'Prestamos el servicio con esfuerzos razonables de disponibilidad y respaldo. En ningún caso la responsabilidad total del proveedor excederá los montos efectivamente abonados por la clínica durante los últimos tres (3) meses previos al evento reclamado.',
  },
  {
    title: '8. Legislación aplicable',
    content:
      'Estos términos se rigen por las leyes de la República del Perú. Cualquier controversia derivada de su interpretación o ejecución se someterá a los jueces y tribunales competentes del Perú.',
  },
]

export default function TerminosPage() {
  return (
    <main className="px-4 py-12 sm:px-6 lg:px-8">
      <div className="mx-auto max-w-3xl">
        <div
          role="note"
          className="mb-8 flex items-start gap-2.5 rounded-lg border border-border bg-warning-soft p-4 text-xs text-warning-strong"
        >
          <AlertTriangle className="mt-0.5 h-4 w-4 shrink-0" aria-hidden="true" />
          <span>
            <strong>Pendiente de revisión legal:</strong> este texto corresponde a un borrador base para el lanzamiento
            de {BRAND_NAME} y debe ser revisado y aprobado por asesoría legal antes de su publicación definitiva.
          </span>
        </div>

        <h1 className="text-3xl font-semibold tracking-tight text-foreground">Términos de servicio</h1>
        <p className="mt-2 text-sm text-muted-foreground">Versión base · República del Perú</p>

        <div className="mt-8 space-y-6">
          {SECTIONS.map(({ title, content }) => (
            <section key={title} className="space-y-2">
              <h2 className="text-base font-semibold text-foreground">{title}</h2>
              <p className="text-sm leading-relaxed text-muted-foreground">{content}</p>
            </section>
          ))}
        </div>

        <p className="mt-10 border-t border-border pt-6 text-sm text-muted-foreground">
          Consultas sobre estos términos:{' '}
          <a href={`mailto:${CONTACT.email}`} className="font-medium text-foreground underline hover:text-primary">
            {CONTACT.email}
          </a>
        </p>
      </div>
    </main>
  )
}
