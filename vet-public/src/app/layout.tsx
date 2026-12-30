import type { Metadata, Viewport } from 'next'
import Header from '@/components/Header'
import Footer from '@/components/Footer'
import { BRAND_NAME, SITE_URL } from '@/lib/site'
import './globals.css'

const DESCRIPTION =
  'Sistema veterinario en la nube para clínicas del Perú: agenda, historia clínica, consultorio, ventas, caja, inventario, finanzas, portal del cliente y módulos extra opcionales. Prueba gratis 14 días, sin tarjeta.'

export const metadata: Metadata = {
  metadataBase: new URL(SITE_URL),
  title: {
    default: `${BRAND_NAME} — Sistema de gestión para clínicas veterinarias`,
    template: `%s | ${BRAND_NAME}`,
  },
  description: DESCRIPTION,
  applicationName: BRAND_NAME,
  alternates: { canonical: '/' },
  openGraph: {
    title: `${BRAND_NAME} — Sistema de gestión para clínicas veterinarias`,
    description: DESCRIPTION,
    url: SITE_URL,
    siteName: BRAND_NAME,
    locale: 'es_PE',
    type: 'website',
  },
  twitter: {
    card: 'summary_large_image',
    title: BRAND_NAME,
    description: DESCRIPTION,
  },
  robots: { index: true, follow: true },
}

export const viewport: Viewport = {
  width: 'device-width',
  initialScale: 1,
}

const THEME_INIT_SCRIPT = `(function(){try{var k='gaedet-vet-theme';var s=localStorage.getItem(k);var d=s?s==='dark':window.matchMedia('(prefers-color-scheme: dark)').matches;document.documentElement.classList.toggle('dark',d);}catch(e){}})();`

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="es" suppressHydrationWarning>
      <head>
        <script dangerouslySetInnerHTML={{ __html: THEME_INIT_SCRIPT }} />
      </head>
      <body className="flex min-h-screen flex-col bg-background text-foreground">
        <a
          href="#contenido"
          className="sr-only focus:not-sr-only focus:fixed focus:left-3 focus:top-3 focus:z-[60] focus:rounded-md focus:border focus:border-border focus:bg-card focus:px-3 focus:py-2 focus:text-sm focus:text-foreground focus:shadow-sm"
        >
          Saltar al contenido
        </a>
        <Header />
        <div id="contenido" className="flex-1">
          {children}
        </div>
        <Footer />
      </body>
    </html>
  )
}
