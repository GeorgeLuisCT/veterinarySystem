'use client'

import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { Loader2, Pencil, Plus, Trash2 } from 'lucide-react'
import { useAuth } from '@/components/AuthContext'
import { Modal } from '@/components/ui/Modal'
import {
  Alert,
  Badge,
  Button,
  EmptyState,
  Field,
  Input,
  LoadingState,
  PageContainer,
  PageHeader,
  PageSection,
  Select,
  Textarea,
} from '@/components/ui/primitives'
import { getErrorMessage, platformApi } from '@/lib/api'
import { formatLimit, formatMoney } from '@/lib/format'
import type {
  AddonTier,
  AdminAddon,
  AdminPlan,
  PricingModel,
  SaveAddonInput,
  SavePlanInput,
} from '@/lib/types'

const EMPTY_PLAN: SavePlanInput = {
  code: '',
  name: '',
  monthlyPrice: 79,
  currency: 'PEN',
  maxUsers: 3,
  maxBranches: 1,
  yearlyMonths: 10,
  bundleMinAddons: 3,
  bundleDiscountPercent: 10,
  features: [],
  supportLevel: 'email',
  highlighted: false,
  isActive: true,
  sortOrder: 10,
}

const EMPTY_ADDON: SaveAddonInput = {
  code: '',
  name: '',
  description: '',
  category: 'feature',
  pricingModel: 'Flat',
  unitPrice: 0,
  unitSize: 1,
  unitLabel: '',
  tiers: [],
  resource: null,
  quotaMetric: null,
  maxQuantity: null,
  countsForBundle: true,
  isActive: true,
  sortOrder: 100,
}

const MODEL_LABELS: Record<PricingModel, string> = {
  Flat: 'Precio fijo mensual',
  PerUnit: 'Por bloque de unidades',
  Graduated: 'Tramos por cantidad acumulada',
  Levels: 'Niveles de cupo mensual',
}

const RESOURCE_LABELS: Record<string, string> = {
  users: 'Usuarios activos',
  branches: 'Sucursales',
}

function summarizeAddonPrice(a: AdminAddon): string {
  switch (a.pricingModel) {
    case 'Flat':
      return `${formatMoney(a.unitPrice)}/mes`
    case 'PerUnit':
      return `${formatMoney(a.unitPrice)}/mes cada ${a.unitSize} ${a.unitLabel}`
    case 'Levels':
      return a.tiers.map((t) => `${t.upTo}: ${formatMoney(t.price)}`).join(' · ') || '—'
    case 'Graduated':
      return (
        a.tiers
          .map((t) => `${t.upTo === null ? 'resto' : `≤${t.upTo}`}: ${formatMoney(t.price)}`)
          .join(' · ') || '—'
      )
  }
}

const parseNum = (v: string) => (v === '' ? 0 : Number(v))

export default function PlansPage() {
  const { isOwner } = useAuth()
  const [plans, setPlans] = useState<AdminPlan[] | null>(null)
  const [addons, setAddons] = useState<AdminAddon[] | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const [planModal, setPlanModal] = useState<{ id: string | null; form: SavePlanInput } | null>(null)
  const [planFeaturesText, setPlanFeaturesText] = useState('')
  const [addonModal, setAddonModal] = useState<{
    id: string | null
    tenantsCount: number
    form: SaveAddonInput
  } | null>(null)
  const [saving, setSaving] = useState(false)
  const [modalError, setModalError] = useState('')

  const load = useCallback(async () => {
    setLoading(true)
    setError('')
    try {
      const [pList, aList] = await Promise.all([platformApi.listPlans(), platformApi.listAddons()])
      setPlans(pList)
      setAddons(aList)
    } catch (err) {
      setError(getErrorMessage(err, 'No se pudo cargar el catálogo de planes y módulos.'))
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    void load()
  }, [load])

  const openPlan = (plan?: AdminPlan) => {
    setModalError('')
    const form: SavePlanInput = plan
      ? {
          code: plan.code,
          name: plan.name,
          monthlyPrice: plan.monthlyPrice,
          currency: plan.currency,
          maxUsers: plan.maxUsers,
          maxBranches: plan.maxBranches,
          yearlyMonths: plan.yearlyMonths,
          bundleMinAddons: plan.bundleMinAddons,
          bundleDiscountPercent: plan.bundleDiscountPercent,
          features: [...plan.features],
          supportLevel: plan.supportLevel,
          highlighted: plan.highlighted,
          isActive: plan.isActive,
          sortOrder: plan.sortOrder,
        }
      : { ...EMPTY_PLAN }
    setPlanFeaturesText(form.features.join(', '))
    setPlanModal({ id: plan?.id ?? null, form })
  }

  const openAddon = (addon?: AdminAddon) => {
    setModalError('')
    const form: SaveAddonInput = addon
      ? {
          code: addon.code,
          name: addon.name,
          description: addon.description,
          category: addon.category,
          pricingModel: addon.pricingModel,
          unitPrice: addon.unitPrice,
          unitSize: addon.unitSize,
          unitLabel: addon.unitLabel,
          tiers: addon.tiers.map((t) => ({ ...t })),
          resource: addon.resource,
          quotaMetric: addon.quotaMetric,
          maxQuantity: addon.maxQuantity,
          countsForBundle: addon.countsForBundle,
          isActive: addon.isActive,
          sortOrder: addon.sortOrder,
        }
      : { ...EMPTY_ADDON, tiers: [] }
    setAddonModal({ id: addon?.id ?? null, tenantsCount: addon?.tenantsCount ?? 0, form })
  }

  const savePlan = async (e: FormEvent) => {
    e.preventDefault()
    if (!planModal) return
    setSaving(true)
    setModalError('')
    setNotice('')
    const dto: SavePlanInput = {
      ...planModal.form,
      features: planFeaturesText
        .split(/[,\n]/)
        .map((s) => s.trim())
        .filter(Boolean),
    }
    try {
      if (planModal.id) {
        await platformApi.updatePlan(planModal.id, dto)
        setNotice(`Plan «${dto.name}» actualizado.`)
      } else {
        await platformApi.createPlan(dto)
        setNotice(`Plan «${dto.name}» creado.`)
      }
      setPlanModal(null)
      await load()
    } catch (err) {
      setModalError(getErrorMessage(err, 'No se pudo guardar el plan.'))
    } finally {
      setSaving(false)
    }
  }

  const saveAddon = async (e: FormEvent) => {
    e.preventDefault()
    if (!addonModal) return
    setSaving(true)
    setModalError('')
    setNotice('')
    try {
      if (addonModal.id) {
        await platformApi.updateAddon(addonModal.id, addonModal.form)
        setNotice(`Módulo «${addonModal.form.name}» actualizado.`)
      } else {
        await platformApi.createAddon(addonModal.form)
        setNotice(`Módulo «${addonModal.form.name}» creado.`)
      }
      setAddonModal(null)
      await load()
    } catch (err) {
      setModalError(getErrorMessage(err, 'No se pudo guardar el módulo.'))
    } finally {
      setSaving(false)
    }
  }

  const setPlanField = <K extends keyof SavePlanInput>(k: K, v: SavePlanInput[K]) => {
    setPlanModal((prev) => (prev ? { ...prev, form: { ...prev.form, [k]: v } } : prev))
  }

  const setAddonField = <K extends keyof SaveAddonInput>(k: K, v: SaveAddonInput[K]) => {
    setAddonModal((prev) => (prev ? { ...prev, form: { ...prev.form, [k]: v } } : prev))
  }

  const updateTier = (idx: number, patch: Partial<AddonTier>) => {
    setAddonModal((prev) => {
      if (!prev) return prev
      const tiers = prev.form.tiers.map((t, i) => (i === idx ? { ...t, ...patch } : t))
      return { ...prev, form: { ...prev.form, tiers } }
    })
  }

  const af = addonModal?.form
  const usesTiers = af?.pricingModel === 'Graduated' || af?.pricingModel === 'Levels'

  return (
    <PageContainer>
      <PageHeader
        title="Planes y módulos"
        description="Catálogo modular en soles. Los cambios se reflejan de inmediato en la web pública y aplican a nuevas contrataciones y renovaciones. Límite −1 equivale a ilimitado."
      />

      {notice && <Alert tone="success">{notice}</Alert>}
      {error && (
        <Alert
          tone="danger"
          action={
            <Button variant="outline" size="sm" onClick={() => void load()}>
              Reintentar
            </Button>
          }
        >
          {error}
        </Alert>
      )}

      {loading && !plans ? (
        <LoadingState label="Cargando planes y módulos…" />
      ) : (
        <div className="space-y-8">
          {/* Plan base */}
          <PageSection
            title="Plan base"
            description="Incluye lo esencial de la clínica y define las reglas de ciclo anual y descuento por paquete."
            actions={
              isOwner ? (
                <Button variant="outline" size="sm" onClick={() => openPlan()}>
                  <Plus className="h-4 w-4" />
                  Nuevo plan
                </Button>
              ) : undefined
            }
          >
            {plans && plans.length === 0 ? (
              <EmptyState title="No hay planes configurados" />
            ) : (
              <div className="overflow-x-auto rounded-lg border border-border bg-card">
                <table className="w-full text-left text-sm">
                  <thead className="border-b border-border bg-muted/50 text-xs uppercase text-muted-foreground">
                    <tr>
                      <th className="px-4 py-3">Plan</th>
                      <th className="px-4 py-3">Precio mensual</th>
                      <th className="px-4 py-3">Incluye</th>
                      <th className="px-4 py-3">Anual</th>
                      <th className="px-4 py-3">Paquete</th>
                      <th className="px-4 py-3">Clínicas</th>
                      <th className="px-4 py-3">Estado</th>
                      {isOwner && <th className="px-4 py-3 text-right">Editar</th>}
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-border">
                    {plans?.map((p) => (
                      <tr key={p.id} className="hover:bg-muted/40">
                        <td className="px-4 py-3">
                          <p className="font-medium text-foreground">{p.name}</p>
                          <p className="font-mono text-xs text-muted-foreground">{p.code}</p>
                        </td>
                        <td className="px-4 py-3 font-medium text-foreground">
                          {formatMoney(p.monthlyPrice, p.currency)}
                        </td>
                        <td className="px-4 py-3 text-xs text-muted-foreground">
                          {formatLimit(p.maxUsers)} usuarios · {formatLimit(p.maxBranches)} sede(s)
                        </td>
                        <td className="px-4 py-3 text-xs text-muted-foreground">
                          {p.yearlyMonths} de 12 meses
                        </td>
                        <td className="px-4 py-3 text-xs text-muted-foreground">
                          {p.bundleMinAddons > 0 && p.bundleDiscountPercent > 0
                            ? `−${p.bundleDiscountPercent} % desde ${p.bundleMinAddons} módulos`
                            : 'Sin descuento'}
                        </td>
                        <td className="px-4 py-3 text-foreground">{p.tenantsCount}</td>
                        <td className="px-4 py-3">
                          <Badge tone={p.isActive ? 'success' : 'neutral'}>
                            {p.isActive ? 'Publicado' : 'Retirado'}
                          </Badge>
                        </td>
                        {isOwner && (
                          <td className="px-4 py-3 text-right">
                            <Button
                              variant="ghost"
                              size="icon"
                              aria-label={`Editar plan ${p.name}`}
                              onClick={() => openPlan(p)}
                            >
                              <Pencil className="h-4 w-4" />
                            </Button>
                          </td>
                        )}
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </PageSection>

          {/* Catálogo de módulos */}
          <PageSection
            title="Catálogo de módulos extra"
            description="Capacidad amplía límites (usuarios o sucursales); funcionalidad habilita módulos específicos. Un módulo retirado deja de venderse pero quien ya lo tiene lo conserva."
            actions={
              isOwner ? (
                <Button size="sm" onClick={() => openAddon()}>
                  <Plus className="h-4 w-4" />
                  Nuevo módulo
                </Button>
              ) : undefined
            }
          >
            {addons && addons.length === 0 ? (
              <EmptyState title="No hay módulos en el catálogo" />
            ) : (
              <div className="overflow-x-auto rounded-lg border border-border bg-card">
                <table className="w-full text-left text-sm">
                  <thead className="border-b border-border bg-muted/50 text-xs uppercase text-muted-foreground">
                    <tr>
                      <th className="px-4 py-3">Módulo</th>
                      <th className="px-4 py-3">Tipo / Modelo</th>
                      <th className="px-4 py-3">Precio</th>
                      <th className="px-4 py-3">Clínicas</th>
                      <th className="px-4 py-3">Estado</th>
                      {isOwner && <th className="px-4 py-3 text-right">Editar</th>}
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-border">
                    {addons?.map((a) => (
                      <tr key={a.id} className="hover:bg-muted/40">
                        <td className="px-4 py-3">
                          <p className="font-medium text-foreground">{a.name}</p>
                          <p className="font-mono text-xs text-muted-foreground">{a.code}</p>
                        </td>
                        <td className="px-4 py-3 text-xs text-muted-foreground">
                          <div className="font-medium text-foreground">
                            {a.category === 'capacity'
                              ? `Capacidad · ${RESOURCE_LABELS[a.resource ?? ''] ?? a.resource}`
                              : 'Funcionalidad'}
                          </div>
                          <div>{MODEL_LABELS[a.pricingModel]}</div>
                          {a.quotaMetric && <div>Cupo: {a.quotaMetric}</div>}
                        </td>
                        <td className="px-4 py-3 text-xs text-foreground">
                          {summarizeAddonPrice(a)}
                        </td>
                        <td className="px-4 py-3 text-foreground">{a.tenantsCount}</td>
                        <td className="px-4 py-3">
                          <Badge tone={a.isActive ? 'success' : 'neutral'}>
                            {a.isActive ? 'A la venta' : 'Retirado'}
                          </Badge>
                        </td>
                        {isOwner && (
                          <td className="px-4 py-3 text-right">
                            <Button
                              variant="ghost"
                              size="icon"
                              aria-label={`Editar módulo ${a.name}`}
                              onClick={() => openAddon(a)}
                            >
                              <Pencil className="h-4 w-4" />
                            </Button>
                          </td>
                        )}
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </PageSection>
        </div>
      )}

      {/* Modal crear/editar plan */}
      <Modal
        open={planModal !== null}
        title={planModal?.id ? 'Editar plan base' : 'Nuevo plan base'}
        onClose={() => !saving && setPlanModal(null)}
        maxWidth="max-w-xl"
      >
        {planModal && (
          <form onSubmit={savePlan} className="space-y-4">
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <Field label="Código" htmlFor="p-code">
                <Input
                  id="p-code"
                  required
                  disabled={Boolean(planModal.id)}
                  value={planModal.form.code}
                  placeholder="clinica"
                  onChange={(e) => setPlanField('code', e.target.value.toLowerCase())}
                />
              </Field>
              <Field label="Nombre" htmlFor="p-name">
                <Input
                  id="p-name"
                  required
                  value={planModal.form.name}
                  placeholder="Clínica"
                  onChange={(e) => setPlanField('name', e.target.value)}
                />
              </Field>
              <Field label="Precio mensual" htmlFor="p-price">
                <Input
                  id="p-price"
                  type="number"
                  min={0}
                  step="0.01"
                  required
                  value={planModal.form.monthlyPrice}
                  onChange={(e) => setPlanField('monthlyPrice', parseNum(e.target.value))}
                />
              </Field>
              <Field label="Moneda" htmlFor="p-cur">
                <Input
                  id="p-cur"
                  maxLength={3}
                  required
                  value={planModal.form.currency}
                  onChange={(e) => setPlanField('currency', e.target.value.toUpperCase())}
                />
              </Field>
              <Field label="Usuarios incluidos" htmlFor="p-users" hint="-1 = ilimitado">
                <Input
                  id="p-users"
                  type="number"
                  min={-1}
                  required
                  value={planModal.form.maxUsers}
                  onChange={(e) => setPlanField('maxUsers', parseNum(e.target.value))}
                />
              </Field>
              <Field label="Sucursales incluidas" htmlFor="p-branches" hint="-1 = ilimitado">
                <Input
                  id="p-branches"
                  type="number"
                  min={-1}
                  required
                  value={planModal.form.maxBranches}
                  onChange={(e) => setPlanField('maxBranches', parseNum(e.target.value))}
                />
              </Field>
              <Field label="Meses cobrados en ciclo anual" htmlFor="p-yearly" hint="1–12">
                <Input
                  id="p-yearly"
                  type="number"
                  min={1}
                  max={12}
                  required
                  value={planModal.form.yearlyMonths}
                  onChange={(e) => setPlanField('yearlyMonths', parseNum(e.target.value))}
                />
              </Field>
              <Field label="Nivel de soporte" htmlFor="p-support">
                <Select
                  id="p-support"
                  value={planModal.form.supportLevel}
                  onChange={(e) => setPlanField('supportLevel', e.target.value)}
                >
                  <option value="email">Correo</option>
                  <option value="email_chat">Correo y chat</option>
                  <option value="priority">Prioritario</option>
                </Select>
              </Field>
              <Field label="Paquete: mínimo módulos" htmlFor="p-bmin">
                <Input
                  id="p-bmin"
                  type="number"
                  min={0}
                  value={planModal.form.bundleMinAddons}
                  onChange={(e) => setPlanField('bundleMinAddons', parseNum(e.target.value))}
                />
              </Field>
              <Field label="Paquete: descuento (%)" htmlFor="p-bdisc">
                <Input
                  id="p-bdisc"
                  type="number"
                  min={0}
                  max={100}
                  step="0.5"
                  value={planModal.form.bundleDiscountPercent}
                  onChange={(e) => setPlanField('bundleDiscountPercent', parseNum(e.target.value))}
                />
              </Field>
              <Field label="Orden" htmlFor="p-order">
                <Input
                  id="p-order"
                  type="number"
                  value={planModal.form.sortOrder}
                  onChange={(e) => setPlanField('sortOrder', parseNum(e.target.value))}
                />
              </Field>
            </div>

            <Field
              label="Funcionalidades incluidas"
              htmlFor="p-feat"
              hint="separadas por coma (informativo para la web)"
            >
              <Textarea
                id="p-feat"
                rows={2}
                value={planFeaturesText}
                onChange={(e) => setPlanFeaturesText(e.target.value)}
              />
            </Field>

            <div className="flex flex-wrap gap-6 text-sm text-foreground">
              <label className="flex cursor-pointer items-center gap-2">
                <input
                  type="checkbox"
                  checked={planModal.form.highlighted}
                  onChange={(e) => setPlanField('highlighted', e.target.checked)}
                />
                Destacado
              </label>
              <label className="flex cursor-pointer items-center gap-2">
                <input
                  type="checkbox"
                  checked={planModal.form.isActive}
                  onChange={(e) => setPlanField('isActive', e.target.checked)}
                />
                Publicado (activo)
              </label>
            </div>

            {modalError && <Alert tone="danger">{modalError}</Alert>}

            <div className="flex justify-end gap-2 pt-2">
              <Button variant="outline" disabled={saving} onClick={() => setPlanModal(null)}>
                Cancelar
              </Button>
              <Button type="submit" disabled={saving}>
                {saving && <Loader2 className="h-4 w-4 animate-spin" />}
                Guardar plan
              </Button>
            </div>
          </form>
        )}
      </Modal>

      {/* Modal crear/editar módulo */}
      <Modal
        open={addonModal !== null}
        title={addonModal?.id ? 'Editar módulo' : 'Nuevo módulo'}
        onClose={() => !saving && setAddonModal(null)}
        maxWidth="max-w-xl"
      >
        {addonModal && af && (
          <form onSubmit={saveAddon} className="space-y-4">
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <Field label="Código" htmlFor="a-code" hint="minúsculas y _">
                <Input
                  id="a-code"
                  required
                  disabled={Boolean(addonModal.id)}
                  value={af.code}
                  placeholder="laboratory"
                  onChange={(e) => setAddonField('code', e.target.value.toLowerCase())}
                />
              </Field>
              <Field label="Nombre" htmlFor="a-name">
                <Input
                  id="a-name"
                  required
                  value={af.name}
                  placeholder="Laboratorio clínico"
                  onChange={(e) => setAddonField('name', e.target.value)}
                />
              </Field>
              <Field label="Categoría" htmlFor="a-cat">
                <Select
                  id="a-cat"
                  value={af.category}
                  disabled={addonModal.tenantsCount > 0}
                  onChange={(e) => {
                    const category = e.target.value as 'capacity' | 'feature'
                    setAddonModal((prev) => {
                      if (!prev) return prev
                      const nextModel: PricingModel =
                        category === 'capacity' &&
                        (prev.form.pricingModel === 'Flat' || prev.form.pricingModel === 'Levels')
                          ? 'PerUnit'
                          : prev.form.pricingModel
                      return {
                        ...prev,
                        form: {
                          ...prev.form,
                          category,
                          resource: category === 'capacity' ? prev.form.resource ?? 'users' : null,
                          pricingModel: nextModel,
                          countsForBundle: category === 'feature',
                        },
                      }
                    })
                  }}
                >
                  <option value="feature">Funcionalidad</option>
                  <option value="capacity">Capacidad</option>
                </Select>
              </Field>

              {af.category === 'capacity' ? (
                <Field label="Recurso que amplía" htmlFor="a-res">
                  <Select
                    id="a-res"
                    value={af.resource ?? 'users'}
                    onChange={(e) => setAddonField('resource', e.target.value)}
                  >
                    <option value="users">Usuarios activos</option>
                    <option value="branches">Sucursales</option>
                  </Select>
                </Field>
              ) : (
                <div />
              )}

              <Field label="Descripción" htmlFor="a-desc" className="sm:col-span-2">
                <Textarea
                  id="a-desc"
                  rows={2}
                  maxLength={500}
                  value={af.description}
                  onChange={(e) => setAddonField('description', e.target.value)}
                />
              </Field>

              <Field label="Modelo de precio" htmlFor="a-model" className="sm:col-span-2">
                <Select
                  id="a-model"
                  value={af.pricingModel}
                  disabled={addonModal.tenantsCount > 0}
                  onChange={(e) => setAddonField('pricingModel', e.target.value as PricingModel)}
                >
                  {(af.category === 'capacity'
                    ? (['PerUnit', 'Graduated'] as const)
                    : (['Flat', 'PerUnit', 'Levels'] as const)
                  ).map((m) => (
                    <option key={m} value={m}>
                      {MODEL_LABELS[m]}
                    </option>
                  ))}
                </Select>
              </Field>

              {(af.pricingModel === 'Flat' || af.pricingModel === 'PerUnit') && (
                <Field
                  label={af.pricingModel === 'Flat' ? 'Precio mensual (S/)' : 'Precio por bloque (S/)'}
                  htmlFor="a-price"
                >
                  <Input
                    id="a-price"
                    type="number"
                    min={0}
                    step="0.01"
                    value={af.unitPrice}
                    onChange={(e) => setAddonField('unitPrice', parseNum(e.target.value))}
                  />
                </Field>
              )}

              {af.pricingModel === 'PerUnit' && (
                <Field label="Tamaño del bloque" htmlFor="a-size">
                  <Input
                    id="a-size"
                    type="number"
                    min={1}
                    value={af.unitSize}
                    onChange={(e) => setAddonField('unitSize', Math.max(1, parseNum(e.target.value)))}
                  />
                </Field>
              )}

              <Field
                label="Etiqueta de unidad"
                htmlFor="a-unit"
                hint={af.category === 'capacity' ? 'obligatorio (ej. usuarios)' : 'opcional'}
              >
                <Input
                  id="a-unit"
                  value={af.unitLabel}
                  placeholder="usuarios"
                  onChange={(e) => setAddonField('unitLabel', e.target.value)}
                />
              </Field>

              <Field label="Cantidad máxima" htmlFor="a-max" hint="vacío = sin tope">
                <Input
                  id="a-max"
                  type="number"
                  min={1}
                  value={af.maxQuantity ?? ''}
                  onChange={(e) =>
                    setAddonField('maxQuantity', e.target.value === '' ? null : parseNum(e.target.value))
                  }
                />
              </Field>

              {af.pricingModel === 'Levels' && (
                <Field
                  label="Métrica de cupo (quotaMetric)"
                  htmlFor="a-metric"
                  className="sm:col-span-2"
                >
                  <Input
                    id="a-metric"
                    required
                    placeholder="ej. whatsapp_messages"
                    value={af.quotaMetric ?? ''}
                    onChange={(e) => setAddonField('quotaMetric', e.target.value || null)}
                  />
                </Field>
              )}
            </div>

            {usesTiers && (
              <div className="space-y-2.5 rounded-lg border border-border bg-muted/30 p-3">
                <div className="flex items-center justify-between gap-2">
                  <p className="text-xs font-semibold text-foreground">
                    {af.pricingModel === 'Levels'
                      ? 'Niveles (cupo mensual → precio mensual S/)'
                      : 'Tramos (hasta unidad N contando las del plan → precio unitario S/)'}
                  </p>
                  <Button
                    variant="outline"
                    size="sm"
                    onClick={() =>
                      setAddonField('tiers', [...af.tiers, { upTo: null, price: 0 }])
                    }
                  >
                    <Plus className="h-3.5 w-3.5" />
                    Agregar {af.pricingModel === 'Levels' ? 'nivel' : 'tramo'}
                  </Button>
                </div>

                {af.tiers.length === 0 ? (
                  <p className="text-xs text-muted-foreground">
                    Agrega al menos un {af.pricingModel === 'Levels' ? 'nivel' : 'tramo'}.
                  </p>
                ) : (
                  <div className="space-y-2">
                    {af.tiers.map((tier, idx) => (
                      <div key={idx} className="flex items-center gap-2">
                        <Input
                          type="number"
                          min={1}
                          placeholder={
                            af.pricingModel === 'Levels' ? 'Cupo mensual' : 'Hasta (vacío = resto)'
                          }
                          value={tier.upTo ?? ''}
                          onChange={(e) =>
                            updateTier(idx, {
                              upTo: e.target.value === '' ? null : parseNum(e.target.value),
                            })
                          }
                        />
                        <span className="text-xs text-muted-foreground">→</span>
                        <Input
                          type="number"
                          min={0}
                          step="0.01"
                          placeholder="Precio S/"
                          value={tier.price}
                          onChange={(e) => updateTier(idx, { price: parseNum(e.target.value) })}
                        />
                        <Button
                          variant="ghost"
                          size="icon"
                          aria-label="Eliminar tramo"
                          onClick={() =>
                            setAddonField(
                              'tiers',
                              af.tiers.filter((_, j) => j !== idx)
                            )
                          }
                        >
                          <Trash2 className="h-4 w-4 text-destructive" />
                        </Button>
                      </div>
                    ))}
                  </div>
                )}
              </div>
            )}

            <div className="flex flex-wrap items-center gap-5 text-sm text-foreground">
              {af.category === 'feature' && (
                <label className="flex cursor-pointer items-center gap-2">
                  <input
                    type="checkbox"
                    checked={af.countsForBundle}
                    onChange={(e) => setAddonField('countsForBundle', e.target.checked)}
                  />
                  Cuenta para descuento por paquete
                </label>
              )}
              <label className="flex cursor-pointer items-center gap-2">
                <input
                  type="checkbox"
                  checked={af.isActive}
                  onChange={(e) => setAddonField('isActive', e.target.checked)}
                />
                A la venta (activo)
              </label>
              <label className="flex items-center gap-2 text-xs text-muted-foreground">
                Orden
                <Input
                  type="number"
                  className="w-20"
                  value={af.sortOrder}
                  onChange={(e) => setAddonField('sortOrder', parseNum(e.target.value))}
                />
              </label>
            </div>

            {modalError && <Alert tone="danger">{modalError}</Alert>}

            <div className="flex justify-end gap-2 pt-2">
              <Button variant="outline" disabled={saving} onClick={() => setAddonModal(null)}>
                Cancelar
              </Button>
              <Button type="submit" disabled={saving}>
                {saving && <Loader2 className="h-4 w-4 animate-spin" />}
                Guardar módulo
              </Button>
            </div>
          </form>
        )}
      </Modal>
    </PageContainer>
  )
}
