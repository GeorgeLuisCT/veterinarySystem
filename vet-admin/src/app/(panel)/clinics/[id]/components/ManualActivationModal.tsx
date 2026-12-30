'use client'

import { useEffect, useState, type FormEvent } from 'react'
import { Loader2 } from 'lucide-react'
import { getErrorMessage, platformApi } from '@/lib/api'
import { formatMoney } from '@/lib/format'
import type { AdminAddon, AdminPlan, BillingCycle, Payment } from '@/lib/types'
import { Modal } from '@/components/ui/Modal'
import { Alert, Button, Field, Input, Select, Textarea } from '@/components/ui/primitives'

export default function ManualActivationModal({
  open,
  tenantId,
  tenantName,
  onClose,
  onActivated,
}: {
  open: boolean
  tenantId: string
  tenantName: string
  onClose: () => void
  onActivated: (payment: Payment) => void
}) {
  const [plans, setPlans] = useState<AdminPlan[]>([])
  const [addons, setAddons] = useState<AdminAddon[]>([])
  const [planCode, setPlanCode] = useState('')
  const [cycle, setCycle] = useState<BillingCycle>('Monthly')
  const [selectedAddons, setSelectedAddons] = useState<Record<string, number>>({})
  const [amount, setAmount] = useState('')
  const [reference, setReference] = useState('')
  const [note, setNote] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')

  useEffect(() => {
    if (!open) return
    setError('')
    setAmount('')
    setReference('')
    setNote('')
    setCycle('Monthly')
    setSelectedAddons({})

    Promise.all([platformApi.listPlans(), platformApi.listAddons(), platformApi.tenantEntitlements(tenantId)])
      .then(([pList, aList, ent]) => {
        const activePlans = pList.filter((p) => p.isActive)
        setPlans(activePlans)
        setAddons(aList.filter((a) => a.isActive))
        setPlanCode(ent.planCode || activePlans[0]?.code || '')
        setSelectedAddons(Object.fromEntries(ent.addons.map((a) => [a.code, a.quantity])))
      })
      .catch(() => {})
  }, [open, tenantId])

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault()
    setBusy(true)
    setError('')
    try {
      const addonList = Object.entries(selectedAddons)
        .filter(([, q]) => q > 0)
        .map(([code, quantity]) => ({ code, quantity }))

      const payment = await platformApi.activateTenantManual(tenantId, {
        planCode: planCode || undefined,
        cycle,
        amount: amount.trim() === '' ? null : Number(amount),
        reference: reference.trim() || null,
        note: note.trim() || null,
        addons: addonList,
      })
      onActivated(payment)
      onClose()
    } catch (err) {
      setError(getErrorMessage(err, 'No se pudo activar la suscripción.'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <Modal
      open={open}
      title="Activación manual"
      description={`Registra un pago manual (transferencia, Yape/Plin, depósito o cortesía) y activa «${tenantName}».`}
      onClose={() => !busy && onClose()}
      maxWidth="max-w-xl"
    >
      <form onSubmit={handleSubmit} className="space-y-4">
        <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
          <Field label="Plan base" htmlFor="act-plan">
            <Select
              id="act-plan"
              value={planCode}
              onChange={(e) => setPlanCode(e.target.value)}
            >
              {plans.map((p) => (
                <option key={p.id} value={p.code}>
                  {p.name} ({formatMoney(p.monthlyPrice, p.currency)}/mes)
                </option>
              ))}
            </Select>
          </Field>

          <Field label="Ciclo de facturación" htmlFor="act-cycle">
            <Select
              id="act-cycle"
              value={cycle}
              onChange={(e) => setCycle(e.target.value as BillingCycle)}
            >
              <option value="Monthly">Mensual</option>
              <option value="Yearly">Anual</option>
            </Select>
          </Field>

          <Field
            label="Monto cobrado (S/)"
            htmlFor="act-amount"
            hint="vacío = precio calculado"
          >
            <Input
              id="act-amount"
              type="number"
              min={0}
              step="0.01"
              placeholder="Automático"
              value={amount}
              onChange={(e) => setAmount(e.target.value)}
            />
          </Field>

          <Field label="Referencia / operación" htmlFor="act-ref" hint="opcional">
            <Input
              id="act-ref"
              placeholder="Ej. BCP-0049218"
              value={reference}
              onChange={(e) => setReference(e.target.value)}
            />
          </Field>
        </div>

        {addons.length > 0 && (
          <div className="space-y-2">
            <p className="text-sm font-medium text-foreground">Módulos incluidos</p>
            <div className="max-h-48 divide-y divide-border overflow-y-auto rounded-md border border-border">
              {addons.map((a) => {
                const qty = selectedAddons[a.code] ?? 0
                return (
                  <div
                    key={a.code}
                    className="flex items-center justify-between gap-3 px-3 py-2 text-sm"
                  >
                    <span className="truncate text-foreground">{a.name}</span>
                    {a.pricingModel === 'Flat' ? (
                      <label className="flex cursor-pointer items-center gap-2 text-xs">
                        <input
                          type="checkbox"
                          checked={qty > 0}
                          onChange={(e) =>
                            setSelectedAddons((prev) => ({
                              ...prev,
                              [a.code]: e.target.checked ? 1 : 0,
                            }))
                          }
                        />
                        Incluir
                      </label>
                    ) : a.pricingModel === 'Levels' ? (
                      <Select
                        className="w-32"
                        value={qty}
                        onChange={(e) =>
                          setSelectedAddons((prev) => ({
                            ...prev,
                            [a.code]: Number(e.target.value),
                          }))
                        }
                      >
                        <option value={0}>No</option>
                        {a.tiers.map((t) => (
                          <option key={String(t.upTo)} value={t.upTo ?? 0}>
                            {t.upTo}
                          </option>
                        ))}
                      </Select>
                    ) : (
                      <Input
                        type="number"
                        className="w-24"
                        min={0}
                        step={Math.max(1, a.unitSize)}
                        value={qty}
                        onChange={(e) =>
                          setSelectedAddons((prev) => ({
                            ...prev,
                            [a.code]: Math.max(0, Number(e.target.value) || 0),
                          }))
                        }
                      />
                    )}
                  </div>
                )
              })}
            </div>
          </div>
        )}

        <Field label="Nota interna" htmlFor="act-note" hint="opcional">
          <Textarea
            id="act-note"
            rows={2}
            value={note}
            onChange={(e) => setNote(e.target.value)}
            placeholder="Detalle del pago o acuerdo comercial"
          />
        </Field>

        {error && <Alert tone="danger">{error}</Alert>}

        <div className="flex justify-end gap-2 pt-2">
          <Button variant="outline" disabled={busy} onClick={onClose}>
            Cancelar
          </Button>
          <Button type="submit" disabled={busy}>
            {busy && <Loader2 className="h-4 w-4 animate-spin" />}
            Activar clínica
          </Button>
        </div>
      </form>
    </Modal>
  )
}
