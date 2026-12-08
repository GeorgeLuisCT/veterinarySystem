'use client'

import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Loader2, SlidersHorizontal } from 'lucide-react'
import { getErrorMessage, platformApi } from '@/lib/api'
import { formatLimit, formatMoney } from '@/lib/format'
import type { AdminAddon, TenantEntitlements, UsageItem } from '@/lib/types'
import { Modal } from '@/components/ui/Modal'
import {
  Alert,
  Badge,
  Button,
  Card,
  Field,
  Input,
  LoadingState,
  Select,
  Textarea,
} from '@/components/ui/primitives'

function UsageMeter({ label, usage }: { label: string; usage: UsageItem }) {
  const unlimited = usage.limit === -1
  const pct =
    unlimited || usage.limit <= 0 ? 0 : Math.min(100, Math.round((usage.used / usage.limit) * 100))
  const barTone =
    pct >= 95 ? 'bg-destructive' : pct >= 80 ? 'bg-warning' : 'bg-primary'

  return (
    <div className="space-y-1.5 rounded-md border border-border bg-background p-3">
      <div className="flex items-center justify-between text-xs">
        <span className="font-medium text-foreground">{label}</span>
        <span className="text-muted-foreground">
          {usage.used} / {formatLimit(usage.limit)}
        </span>
      </div>
      <div className="h-1.5 w-full rounded-full bg-muted">
        <div
          className={`h-1.5 rounded-full ${unlimited ? 'bg-success' : barTone}`}
          style={{ width: unlimited ? '100%' : `${pct}%` }}
        />
      </div>
    </div>
  )
}

export default function ClinicAddonsSection({
  tenantId,
  isOwner,
  refreshKey,
  onChanged,
}: {
  tenantId: string
  isOwner: boolean
  refreshKey: number
  onChanged: (message: string) => void
}) {
  const [data, setData] = useState<TenantEntitlements | null>(null)
  const [catalog, setCatalog] = useState<AdminAddon[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const [editing, setEditing] = useState<Record<string, number> | null>(null)
  const [reason, setReason] = useState('')
  const [saving, setSaving] = useState(false)
  const [saveError, setSaveError] = useState('')

  const load = useCallback(async () => {
    setLoading(true)
    setError('')
    try {
      const [ent, cat] = await Promise.all([
        platformApi.tenantEntitlements(tenantId),
        platformApi.listAddons(),
      ])
      setData(ent)
      setCatalog(cat)
    } catch (err) {
      setError(getErrorMessage(err, 'No se pudo cargar lo contratado por esta clínica.'))
    } finally {
      setLoading(false)
    }
  }, [tenantId])

  useEffect(() => {
    void load()
  }, [load, refreshKey])

  const openEdit = () => {
    setSaveError('')
    setReason('')
    setEditing(Object.fromEntries((data?.addons ?? []).map((a) => [a.code, a.quantity])))
  }

  const handleSave = async (e: FormEvent) => {
    e.preventDefault()
    if (!editing) return
    setSaving(true)
    setSaveError('')
    try {
      const selection = Object.entries(editing)
        .filter(([, q]) => q > 0)
        .map(([code, quantity]) => ({ code, quantity }))
      const updated = await platformApi.setTenantAddons(tenantId, selection, reason)
      setData(updated)
      setEditing(null)
      onChanged('Módulos contratados actualizados correctamente.')
    } catch (err) {
      setSaveError(getErrorMessage(err, 'No se pudieron actualizar los módulos.'))
    } finally {
      setSaving(false)
    }
  }

  if (loading && !data) return <LoadingState label="Cargando plan y módulos contratados…" />
  if (error && !data) return <Alert tone="danger">{error}</Alert>
  if (!data) return null

  return (
    <Card className="space-y-4">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div>
          <div className="flex flex-wrap items-center gap-2">
            <h3 className="text-base font-semibold text-foreground">
              Plan {data.planName} ({data.planCode})
            </h3>
            {data.isTrial && <Badge tone="info">Prueba gratis con todo habilitado</Badge>}
          </div>
          {data.renewalQuote && (
            <p className="mt-1 text-xs text-muted-foreground">
              Próxima renovación estimada:{' '}
              <span className="font-medium text-foreground">
                {formatMoney(data.renewalQuote.periodTotal, data.renewalQuote.currency)}
              </span>{' '}
              ({data.renewalQuote.cycle === 'Yearly' ? 'anual' : 'mensual'})
            </p>
          )}
        </div>
        {isOwner && (
          <Button variant="outline" size="sm" onClick={openEdit}>
            <SlidersHorizontal className="h-3.5 w-3.5" />
            Ajustar módulos
          </Button>
        )}
      </div>

      {/* Límites y uso */}
      <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-3">
        <UsageMeter label="Usuarios activos" usage={data.users} />
        <UsageMeter label="Sucursales" usage={data.branches} />
        {data.quotas
          .filter((q) => q.limit !== 0)
          .map((q) => (
            <UsageMeter
              key={q.metric}
              label={`Cupo: ${q.metric}`}
              usage={{ used: q.used, limit: q.limit }}
            />
          ))}
      </div>

      {/* Módulos activos */}
      <div className="space-y-2">
        <p className="text-xs font-medium uppercase tracking-wide text-muted-foreground">
          Módulos contratados
        </p>
        {data.addons.length === 0 ? (
          <p className="text-sm text-muted-foreground">
            {data.isTrial
              ? 'Sin módulos adicionales contratados aún (en prueba gratis tiene todos los módulos habilitados).'
              : 'Solo el plan base, sin módulos adicionales.'}
          </p>
        ) : (
          <div className="flex flex-wrap gap-2">
            {data.addons.map((addon) => (
              <div
                key={addon.code}
                className="flex items-center gap-2 rounded-md border border-border bg-background px-3 py-1.5 text-xs"
              >
                <span className="font-medium text-foreground">{addon.name}</span>
                {(addon.category === 'capacity' || addon.quantity > 1) && (
                  <span className="text-muted-foreground">
                    · {addon.quantity} {addon.unitLabel}
                  </span>
                )}
                {addon.pendingQuantity !== null && (
                  <Badge tone="warning">
                    {addon.pendingQuantity === 0
                      ? 'Baja al fin del período'
                      : `Baja a ${addon.pendingQuantity}`}
                  </Badge>
                )}
              </div>
            ))}
          </div>
        )}
      </div>

      {/* Modal ajuste manual */}
      <Modal
        open={editing !== null}
        title="Ajustar módulos manualmente"
        description="Aplica al instante sin generar cobro (cortesías, acuerdos o correcciones) y recalcula la suscripción vigente."
        onClose={() => !saving && setEditing(null)}
        maxWidth="max-w-xl"
      >
        {editing && (
          <form onSubmit={handleSave} className="space-y-3">
            <div className="divide-y divide-border rounded-md border border-border">
              {catalog.map((addon) => {
                const qty = editing[addon.code] ?? 0
                return (
                  <div
                    key={addon.code}
                    className="grid grid-cols-1 items-center gap-2 p-3 sm:grid-cols-[1fr_10rem]"
                  >
                    <div>
                      <p className="text-sm font-medium text-foreground">
                        {addon.name}
                        {!addon.isActive && (
                          <span className="ml-1.5 text-xs text-muted-foreground">(retirado)</span>
                        )}
                      </p>
                      <p className="text-xs text-muted-foreground">
                        {addon.category === 'capacity'
                          ? `Capacidad extra (${addon.unitLabel}${addon.unitSize > 1 ? `, bloques de ${addon.unitSize}` : ''})`
                          : addon.pricingModel === 'Levels'
                            ? 'Nivel de cupo mensual'
                            : 'Módulo de funcionalidad'}
                      </p>
                    </div>
                    {addon.pricingModel === 'Flat' ? (
                      <label className="flex cursor-pointer items-center justify-end gap-2 text-sm text-foreground">
                        <input
                          type="checkbox"
                          checked={qty > 0}
                          onChange={(e) =>
                            setEditing((prev) =>
                              prev ? { ...prev, [addon.code]: e.target.checked ? 1 : 0 } : prev
                            )
                          }
                        />
                        Activo
                      </label>
                    ) : addon.pricingModel === 'Levels' ? (
                      <Select
                        value={qty}
                        onChange={(e) =>
                          setEditing((prev) =>
                            prev ? { ...prev, [addon.code]: Number(e.target.value) } : prev
                          )
                        }
                      >
                        <option value={0}>No activo</option>
                        {addon.tiers.map((t) => (
                          <option key={String(t.upTo)} value={t.upTo ?? 0}>
                            {t.upTo} {addon.unitLabel}
                          </option>
                        ))}
                      </Select>
                    ) : (
                      <Input
                        type="number"
                        min={0}
                        step={Math.max(1, addon.unitSize)}
                        value={qty}
                        onChange={(e) =>
                          setEditing((prev) =>
                            prev
                              ? { ...prev, [addon.code]: Math.max(0, Number(e.target.value) || 0) }
                              : prev
                          )
                        }
                      />
                    )}
                  </div>
                )
              })}
            </div>

            <Field label="Motivo del ajuste" htmlFor="addon-reason" hint="queda en la auditoría">
              <Textarea
                id="addon-reason"
                rows={2}
                value={reason}
                onChange={(e) => setReason(e.target.value)}
                placeholder="Ej. Cortesía comercial por migración anual"
              />
            </Field>

            {saveError && <Alert tone="danger">{saveError}</Alert>}

            <div className="flex justify-end gap-2 pt-2">
              <Button variant="outline" disabled={saving} onClick={() => setEditing(null)}>
                Cancelar
              </Button>
              <Button type="submit" disabled={saving}>
                {saving && <Loader2 className="h-4 w-4 animate-spin" />}
                Guardar cambios
              </Button>
            </div>
          </form>
        )}
      </Modal>
    </Card>
  )
}
