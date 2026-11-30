import type { Metadata } from 'next'
import { AlertTriangle } from 'lucide-react'
import { BRAND_NAME, CONTACT } from '@/lib/site'

export const metadata: Metadata = {
  title: 'Política de privacidad',
  description: `Política base de tratamiento de datos personales de ${BRAND_NAME}, conforme a la Ley N° 29733 de Protección de Datos Personales del Perú.`,
  alternates: { canonical: '/privacidad' },
  openGraph: { url: '/privacidad', title: `Política de privacidad | ${BRAND_NAME}` },
}

const SECTIONS = [
  {
    title: '1. Alcance y marco normativo',
    content: `Esta política describe cómo ${BRAND_NAME} trata los datos personales recopilados a través de su sitio web y plataforma en la nube, en línea con la Ley N° 29733 (Ley de Protección de Datos Personales del Perú) y su reglamento.`,
  },
  {
    title: '2. Datos que recopilamos',
    content:
      'Al registrar una clínica recopilamos datos identificativos y de contacto del negocio y su administrador (nombre de la clínica, nombre del responsable, correo electrónico, usuario y opcionalmente RUC, teléfono y dirección de sede). Dentro de la plataforma, cada clínica registra los datos de su personal, propietarios de mascotas e historiales clínicos bajo su propia responsabilidad como titular del banco de datos.',
  },
  {
    title: '3. Finalidad del tratamiento',
    content:
      'Utilizamos los datos exclusivamente para: (a) crear y operar el entorno de la clínica; (b) gestionar la suscripción, facturación y soporte técnico; (c) mantener la seguridad y auditoría del servicio; y (d) cumplir obligaciones legales aplicables. No vendemos ni cedemos datos personales con fines publicitarios.',
  },
  {
    title: '4. Medidas de seguridad',
    content:
      'Aplicamos medidas técnicas y organizativas acordes a la naturaleza del servicio: cifrado de comunicaciones (HTTPS/TLS), almacenamiento seguro de contraseñas mediante hash (BCrypt), aislamiento lógico de bases de datos por clínica, control de acceso por roles y límites contra intentos abusivos.',
  },
  {
    title: '5. Derechos ARCO',
    content: `Conforme a la Ley N° 29733, los titulares de datos personales pueden ejercer sus derechos de acceso, rectificación, cancelación y oposición escribiendo a ${CONTACT.email}. Cuando se trate de datos de clientes registrados por una clínica usuaria, la solicitud deberá gestionarse ante la propia clínica responsable.`,
  },
  {
    title: '6. Cookies y almacenamiento local',
    content:
      'Este sitio comercial únicamente utiliza almacenamiento local del navegador para recordar la preferencia de tema claro/oscuro. La aplicación de clínicas utiliza cookies estrictamente necesarias para gestionar la sesión autenticada dentro de la ruta de cada clínica.',
  },
  {
    title: '7. Conservación de datos',
    content:
      'Los datos se conservan mientras la cuenta permanezca activa y durante el plazo adicional necesario para atender obligaciones legales, auditoría de seguridad o recuperación solicitada por la clínica tras la cancelación.',
  },
  {
    title: '8. Contacto de privacidad',
    content: `Para ejercer derechos o realizar consultas sobre privacidad, escríbenos a ${CONTACT.email}.`,
  },
]

export default function PrivacidadPage() {
  return (
    <main className="px-4 py-12 sm:px-6 lg:px-8">
      <div className="mx-auto max-w-3xl">
        <div
          role="note"
          className="mb-8 flex items-start gap-2.5 rounded-lg border border-border bg-warning-soft p-4 text-xs text-warning-strong"
        >
          <AlertTriangle className="mt-0.5 h-4 w-4 shrink-0" aria-hidden="true" />
          <span>
            <strong>Pendiente de revisión legal:</strong> texto base sujeto a revisión legal y adecuación formal del
            registro de bancos de datos ante la ANPD antes de su publicación definitiva.
          </span>
        </div>

        <h1 className="text-3xl font-semibold tracking-tight text-foreground">Política de privacidad</h1>
        <p className="mt-2 text-sm text-muted-foreground">
          Versión base · Conforme a la Ley N° 29733 de Protección de Datos Personales del Perú
        </p>

        <div className="mt-8 space-y-6">
          {SECTIONS.map(({ title, content }) => (
            <section key={title} className="space-y-2">
              <h2 className="text-base font-semibold text-foreground">{title}</h2>
              <p className="text-sm leading-relaxed text-muted-foreground">{content}</p>
            </section>
          ))}
        </div>
      </div>
    </main>
  )
}
