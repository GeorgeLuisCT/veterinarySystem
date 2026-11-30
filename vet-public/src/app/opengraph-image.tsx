import { ImageResponse } from 'next/og'
import { BRAND_NAME } from '@/lib/site'

export const alt = `${BRAND_NAME} — Sistema en la nube para clínicas veterinarias del Perú`
export const size = { width: 1200, height: 630 }
export const contentType = 'image/png'

export default function OpengraphImage() {
  return new ImageResponse(
    (
      <div
        style={{
          width: '100%',
          height: '100%',
          display: 'flex',
          flexDirection: 'column',
          justifyContent: 'center',
          padding: 80,
          backgroundColor: '#172033',
          color: '#f8fafc',
        }}
      >
        <div style={{ fontSize: 32, color: '#38bdf8', fontWeight: 600, marginBottom: 24 }}>
          {BRAND_NAME}
        </div>
        <div style={{ fontSize: 68, fontWeight: 700, lineHeight: 1.12 }}>
          Tu clínica veterinaria en orden, de la agenda al cierre de caja
        </div>
        <div style={{ fontSize: 30, color: '#cbd5e1', marginTop: 32 }}>
          Historia clínica · Consultorio · Ventas y caja · Inventario · Portal del cliente
        </div>
        <div style={{ fontSize: 28, color: '#6ee7b7', marginTop: 44 }}>
          Prueba gratis 14 días — sin tarjeta · Precios en soles
        </div>
      </div>
    ),
    size,
  )
}
