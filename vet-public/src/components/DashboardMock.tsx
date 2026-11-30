import { Boxes, CalendarDays, PawPrint, ShoppingCart, Stethoscope, Wallet } from 'lucide-react'

const QUEUE_ROWS = [
  { time: '09:30', pet: 'Luna (Canino)', owner: 'M. Quispe', area: 'Consultorio', tone: 'info' as const, state: 'En consulta' },
  { time: '10:00', pet: 'Michi (Felino)', owner: 'C. Salazar', area: 'Laboratorio', tone: 'warning' as const, state: 'Muestra lista' },
  { time: '10:15', pet: 'Max (Canino)', owner: 'R. Delgado', area: 'Recepción', tone: 'success' as const, state: 'Confirmada' },
  { time: '10:45', pet: 'Nala (Canino)', owner: 'P. Mendoza', area: 'Peluquería', tone: 'neutral' as const, state: 'En espera' },
]

const TONE_CLASS = {
  success: 'bg-success-soft text-success-strong',
  info: 'bg-info-soft text-info-strong',
  warning: 'bg-warning-soft text-warning-strong',
  neutral: 'bg-muted text-muted-foreground',
}

/**
 * Ilustración sobria del panel clínico siguiendo DESIGN_STANDARDS.md (superficies planas, tokens semánticos).
 * Decorativa: oculta a lectores de pantalla.
 */
export default function DashboardMock() {
  return (
    <figure aria-hidden="true" className="mx-auto w-full max-w-2xl select-none">
      <div className="overflow-hidden rounded-lg border border-border bg-card shadow-sm">
        {/* Barra superior estilo navegador */}
        <div className="flex items-center justify-between border-b border-border bg-sidebar px-4 py-2.5">
          <div className="flex items-center gap-2">
            <span className="flex h-6 w-6 items-center justify-center rounded-md bg-primary/15 text-primary">
              <PawPrint className="h-3.5 w-3.5" />
            </span>
            <span className="text-xs font-semibold text-foreground">vet-app.gaedet.com/tu-clinica</span>
          </div>
          <span className="rounded-full bg-success-soft px-2.5 py-0.5 text-[11px] font-medium text-success-strong">
            Sede Principal
          </span>
        </div>

        {/* Cuerpo: barra lateral + contenido clínico plano */}
        <div className="grid grid-cols-1 sm:grid-cols-[150px_1fr]">
          <div className="hidden border-r border-border bg-sidebar p-3 sm:block">
            <p className="mb-2 px-2 text-[10px] font-semibold uppercase tracking-wide text-muted-foreground">
              Clínica
            </p>
            <ul className="space-y-1 text-xs">
              {[
                { icon: CalendarDays, label: 'Agenda', active: true },
                { icon: Stethoscope, label: 'Consultorio', active: false },
                { icon: ShoppingCart, label: 'Punto de venta', active: false },
                { icon: Wallet, label: 'Caja', active: false },
                { icon: Boxes, label: 'Inventario', active: false },
              ].map(({ icon: Icon, label, active }) => (
                <li
                  key={label}
                  className={`flex items-center gap-2 rounded-md px-2 py-1.5 ${
                    active ? 'bg-accent font-medium text-accent-foreground' : 'text-muted-foreground'
                  }`}
                >
                  <Icon className="h-3.5 w-3.5 shrink-0" />
                  <span>{label}</span>
                </li>
              ))}
            </ul>
          </div>

          <div className="space-y-4 bg-background p-4">
            <div className="flex items-center justify-between">
              <div>
                <p className="text-sm font-semibold text-foreground">Recepción y consultorio</p>
                <p className="text-[11px] text-muted-foreground">Resumen operativo del turno</p>
              </div>
              <span className="rounded-md bg-primary px-2.5 py-1 text-[11px] font-medium text-primary-foreground">
                + Nueva cita
              </span>
            </div>

            <div className="grid grid-cols-2 gap-2 sm:grid-cols-4">
              {[
                { label: 'Citas hoy', value: '14' },
                { label: 'En consulta', value: '3' },
                { label: 'Hospitalizados', value: '4' },
                { label: 'Caja turno', value: 'S/ 845' },
              ].map((stat) => (
                <div key={stat.label} className="rounded-lg border border-border bg-card p-2.5">
                  <p className="text-[11px] text-muted-foreground">{stat.label}</p>
                  <p className="mt-0.5 text-base font-bold text-foreground">{stat.value}</p>
                </div>
              ))}
            </div>

            <div className="overflow-hidden rounded-lg border border-border bg-card">
              <div className="border-b border-border bg-muted/60 px-3 py-1.5 text-[11px] font-medium text-muted-foreground">
                Atenciones en curso
              </div>
              <div className="divide-y divide-border">
                {QUEUE_ROWS.map((row) => (
                  <div key={row.time + row.pet} className="flex items-center justify-between gap-2 px-3 py-2 text-xs">
                    <div className="min-w-0">
                      <p className="truncate font-medium text-foreground">
                        <span className="mr-1.5 font-mono text-[11px] text-muted-foreground">{row.time}</span>
                        {row.pet}
                      </p>
                      <p className="truncate text-[11px] text-muted-foreground">
                        {row.owner} · {row.area}
                      </p>
                    </div>
                    <span className={`shrink-0 rounded-full px-2 py-0.5 text-[10px] font-medium ${TONE_CLASS[row.tone]}`}>
                      {row.state}
                    </span>
                  </div>
                ))}
              </div>
            </div>
          </div>
        </div>
      </div>
      <figcaption className="mt-2 text-center text-xs text-muted-foreground">
        Ilustración referencial del panel de Gaedet Vet
      </figcaption>
    </figure>
  )
}
