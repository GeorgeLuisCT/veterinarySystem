import type { MetadataRoute } from 'next'
import { SITE_URL } from '@/lib/site'

export default function sitemap(): MetadataRoute.Sitemap {
  const routes: [string, number][] = [
    ['', 1],
    ['/funcionalidades', 0.9],
    ['/precios', 0.9],
    ['/registro', 0.8],
    ['/contacto', 0.6],
    ['/terminos', 0.2],
    ['/privacidad', 0.2],
  ]

  return routes.map(([path, priority]) => ({
    url: `${SITE_URL}${path}`,
    lastModified: new Date(),
    changeFrequency: 'monthly',
    priority,
  }))
}
