import Link from 'next/link'
import { Facebook, Instagram, Linkedin, PawPrint } from 'lucide-react'
import { APP_URL, BRAND_NAME, CONTACT, SOCIAL } from '@/lib/site'

const SOCIAL_ICONS = {
  linkedin: Linkedin,
  facebook: Facebook,
  instagram: Instagram,
} as const

export default function Footer() {
  return (
    <footer className="border-t border-border bg-sidebar text-muted-foreground">
      <div className="mx-auto max-w-screen-2xl px-4 py-12 sm:px-6 lg:px-8">
        <div className="grid grid-cols-1 gap-8 md:grid-cols-4">
          <div className="space-y-3">
            <div className="flex items-center gap-2 text-foreground">
              <span className="flex h-8 w-8 items-center justify-center rounded-lg bg-primary/15 text-primary">
                <PawPrint className="h-4 w-4" aria-hidden="true" />
              </span>
              <span className="text-base font-semibold tracking-tight">{BRAND_NAME}</span>
            </div>
            <p className="text-sm leading-relaxed">
              Sistema clínico y administrativo en la nube para clínicas veterinarias del Perú.
            </p>
            {SOCIAL.length > 0 && (
              <ul className="flex gap-3 pt-1">
                {SOCIAL.map(({ key, label, url }) => {
                  const Icon = SOCIAL_ICONS[key as keyof typeof SOCIAL_ICONS]
                  return (
                    <li key={key}>
                      <a
                        href={url}
                        target="_blank"
                        rel="noopener noreferrer"
                        aria-label={label}
                        className="inline-flex h-8 w-8 items-center justify-center rounded-md border border-border bg-card text-muted-foreground transition-colors hover:text-foreground"
                      >
                        <Icon className="h-4 w-4" />
                      </a>
                    </li>
                  )
                })}
              </ul>
            )}
          </div>

          <nav aria-label="Producto">
            <h3 className="mb-3 text-sm font-semibold text-foreground">Producto</h3>
            <ul className="space-y-2 text-sm">
              <li>
                <Link href="/funcionalidades" className="transition-colors hover:text-foreground">
                  Funcionalidades
                </Link>
              </li>
              <li>
                <Link href="/precios" className="transition-colors hover:text-foreground">
                  Precios y calculadora
                </Link>
              </li>
              <li>
                <Link href="/registro" className="transition-colors hover:text-foreground">
                  Prueba gratis 14 días
                </Link>
              </li>
              <li>
                <a href={APP_URL} className="transition-colors hover:text-foreground">
                  Ingresar a mi clínica
                </a>
              </li>
            </ul>
          </nav>

          <nav aria-label="Legal">
            <h3 className="mb-3 text-sm font-semibold text-foreground">Legal</h3>
            <ul className="space-y-2 text-sm">
              <li>
                <Link href="/terminos" className="transition-colors hover:text-foreground">
                  Términos de servicio
                </Link>
              </li>
              <li>
                <Link href="/privacidad" className="transition-colors hover:text-foreground">
                  Política de privacidad
                </Link>
              </li>
            </ul>
          </nav>

          <div>
            <h3 className="mb-3 text-sm font-semibold text-foreground">Contacto</h3>
            <ul className="space-y-2 text-sm">
              <li>
                <a href={`mailto:${CONTACT.email}`} className="transition-colors hover:text-foreground">
                  {CONTACT.email}
                </a>
              </li>
              <li>
                <a
                  href={`https://wa.me/${CONTACT.whatsappDigits}`}
                  target="_blank"
                  rel="noopener noreferrer"
                  className="transition-colors hover:text-foreground"
                >
                  WhatsApp: {CONTACT.whatsappDisplay}
                </a>
              </li>
              <li>
                <Link href="/contacto" className="transition-colors hover:text-foreground">
                  Ver canales de atención
                </Link>
              </li>
            </ul>
          </div>
        </div>

        <div className="mt-10 flex flex-col items-center justify-between gap-2 border-t border-border pt-6 text-xs sm:flex-row">
          <p>© {new Date().getFullYear()} Gaedet. Todos los derechos reservados.</p>
          <p>Precios expresados en soles peruanos (PEN).</p>
        </div>
      </div>
    </footer>
  )
}
