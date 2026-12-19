'use client'

import { use, useCallback, useEffect, useState, type FormEvent } from 'react'
import {
  Ban,
  Building2,
  CalendarPlus,
  CheckCircle2,
  CreditCard,
  ExternalLink,
  KeyRound,
  Loader2,
  LogOut,
  RotateCcw,
  Save,
  UserCheck,
  UserX,
} from 'lucide-react'
import { useAuth } from '@/components/AuthContext'
import { ConfirmationDialog, Modal } from '@/components/ui/Modal'
import {
  Alert,
  Badge,
  Button,
  Card,
  EmptyState,
  Field,
  Input,
  LoadingState,
  PageContainer,
  PageHeader,
  PageSection,
  Textarea,
} from '@/components/ui/primitives'
import { getErrorMessage, platformApi } from '@/lib/api'
import {
  APP_PUBLIC_URL,
  formatDate,
  formatDateTime,
  formatMoney,
  PAYMENT_METHOD_LABEL,
  PAYMENT_STATUS_META,
  ROLE_LABEL,
  SUBSCRIPTION_SOURCE_LABEL,
  TENANT_STATUS_META,
} from '@/lib/format'
import type {
  AuditLogEntry,
  Payment,
  Subscription,
  TenantDetail,
  TenantUserItem,
  UpdateTenantInput,
} from '@/lib/types'
import ClinicAddonsSection from './components/ClinicAddonsSection'
import ManualActivationModal from './components/ManualActivationModal'

type TabKey = 'overview' | 'billing' | 'users' | 'payments' | 'audit'

export default function ClinicDetailPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = use(params)
  const { isOwner } = useAuth()

  const [tenant, setTenant] = useState<TenantDetail | null>(null)
  const [subscriptions, setSubscriptions] = useState<Subscription[]>([])
  const [payments, setPayments] = useState<Payment[]>([])
  const [auditLogs, setAuditLogs] = useState<AuditLogEntry[]>([])
  const [tab, setTab] = useState<TabKey>('overview')
  const [entitlementsVersion, setEntitlementsVersion] = useState(0)

  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  // Formulario de edición de datos
  const [editForm, setEditForm] = useState<UpdateTenantInput>({
    name: '',
    ruc: '',
    contactEmail: '',
    contactPhone: '',
    internalNotes: '',
  })
  const [savingEdit, setSavingEdit] = useState(false)

  // Modales de acciones
  const [suspendOpen, setSuspendOpen] = useState(false)
  const [suspendReason, setSuspendReason] = useState('')
  const [reactivateOpen, setReactivateOpen] = useState(false)
  const [extendOpen, setExtendOpen] = useState(false)
  const [extendDays, setExtendDays] = useState(7)
  const [revokeOpen, setRevokeOpen] = useState(false)
  const [impersonateOpen, setImpersonateOpen] = useState(false)
  const [impersonateReason, setImpersonateReason] = useState('')
  const [impersonateLink, setImpersonateLink] = useState<string | null>(null)
  const [activateOpen, setActivateOpen] = useState(false)
  const [toggleUser, setToggleUser] = useState<TenantUserItem | null>(null)
  const [refundTarget, setRefundTarget] = useState<Payment | null>(null)
  const [auditDetail, setAuditDetail] = useState<AuditLogEntry | null>(null)

  const [actionBusy, setActionBusy] = useState(false)
  const [actionError, setActionError] = useState('')

  const loadAll = useCallback(async () => {
    setLoading(true)
    setError('')
    try {
      const [detail, subs, payRes, audRes] = await Promise.all([
        platformApi.getTenant(id),
        platformApi.tenantSubscriptions(id),
        platformApi.listPayments({ tenantId: id, page: 1, pageSize: 50 }),
        platformApi.listAuditLogs({ tenantId: id, page: 1, pageSize: 50 }),
      ])
      setTenant(detail)
      setEditForm({
        name: detail.name,
        ruc: detail.ruc ?? '',
        contactEmail: detail.contactEmail ?? '',
        contactPhone: detail.contactPhone ?? '',
        internalNotes: detail.internalNotes ?? '',
      })
      setSubscriptions(subs)
      setPayments(payRes.items)
      setAuditLogs(audRes.items)
    } catch (err) {
      setError(getErrorMessage(err, 'No se pudo cargar la ficha de la clínica.'))
    } finally {
      setLoading(false)
    }
  }, [id])

  useEffect(() => {
    void loadAll()
  }, [loadAll])

  const handleSaveEdit = async (e: FormEvent) => {
    e.preventDefault()
    setSavingEdit(true)
    setNotice('')
    setError('')
    try {
      const updated = await platformApi.updateTenant(id, {
        name: editForm.name.trim(),
        ruc: editForm.ruc?.trim() || null,
        contactEmail: editForm.contactEmail?.trim() || null,
        contactPhone: editForm.contactPhone?.trim() || null,
        internalNotes: editForm.internalNotes?.trim() || null,
      })
      setTenant(updated)
      setNotice('Datos de la clínica guardados correctamente.')
      const audRes = await platformApi.listAuditLogs({ tenantId: id, page: 1, pageSize: 50 })
      setAuditLogs(audRes.items)
    } catch (err) {
      setError(getErrorMessage(err, 'No se pudieron guardar los cambios.'))
    } finally {
      setSavingEdit(false)
    }
  }

  const runAction = async (fn: () => Promise<void>, successMessage: string) => {
    setActionBusy(true)
    setActionError('')
    setNotice('')
    try {
      await fn()
      setNotice(successMessage)
      setEntitlementsVersion((v) => v + 1)
      await loadAll()
    } catch (err) {
      setActionError(getErrorMessage(err))
    } finally {
      setActionBusy(false)
    }
  }

  const handleImpersonate = async (e: FormEvent) => {
    e.preventDefault()
    setActionBusy(true)
    setActionError('')
    try {
      const res = await platformApi.impersonateTenant(id, impersonateReason.trim())
      const url = `${APP_PUBLIC_URL}/${res.slug}/login#impersonate=${encodeURIComponent(res.token)}`
      setImpersonateLink(url)
      setImpersonateOpen(false)
      setImpersonateReason('')
      window.open(url, '_blank', 'noopener,noreferrer')
      setNotice('Sesión de soporte generada (vigencia 30 minutos).')
      const audRes = await platformApi.listAuditLogs({ tenantId: id, page: 1, pageSize: 50 })
      setAuditLogs(audRes.items)
    } catch (err) {
      setActionError(getErrorMessage(err, 'No se pudo iniciar la impersonación.'))
    } finally {
      setActionBusy(false)
    }
  }

  if (loading && !tenant) {
    return (
      <PageContainer>
        <LoadingState label="Cargando ficha de clínica…" />
      </PageContainer>
    )
  }

  if (!tenant) {
    return (
      <PageContainer>
        <PageHeader title="Clínica" backHref="/clinics" backLabel="Volver a clínicas" />
        <Alert tone="danger">{error || 'Clínica no encontrada.'}</Alert>
      </PageContainer>
    )
  }

  const statusMeta = TENANT_STATUS_META[tenant.status]
  const canExtendTrial = tenant.status === 'TRIAL' || tenant.status === 'EXPIRED'

  const tabs: Array<{ key: TabKey; label: string; count?: number }> = [
    { key: 'overview', label: 'Datos y notas' },
    { key: 'billing', label: 'Plan y suscripciones', count: subscriptions.length },
    { key: 'users', label: 'Usuarios y sedes', count: tenant.usersCount },
    { key: 'payments', label: 'Pagos', count: payments.length },
    { key: 'audit', label: 'Auditoría', count: auditLogs.length },
  ]

  return (
    <PageContainer>
      <PageHeader
        title={tenant.name}
        description={`/${tenant.slug} · schema ${tenant.schema} · registrada el ${formatDate(tenant.createdAt)}`}
        backHref="/clinics"
        backLabel="Clínicas"
        badge={<Badge tone={statusMeta.tone}>{statusMeta.label}</Badge>}
        actions={
          <>
            <Button
              variant="default"
              onClick={() => {
                setActionError('')
                setImpersonateReason('')
                setImpersonateOpen(true)
              }}
            >
              <KeyRound className="h-4 w-4" />
              Impersonar
            </Button>

            {isOwner && (
              <Button variant="outline" onClick={() => setActivateOpen(true)}>
                <CreditCard className="h-4 w-4" />
                Activación manual
              </Button>
            )}

            {canExtendTrial && (
              <Button
                variant="outline"
                onClick={() => {
                  setActionError('')
                  setExtendDays(7)
                  setExtendOpen(true)
                }}
              >
                <CalendarPlus className="h-4 w-4" />
                Extender prueba
              </Button>
            )}

            <Button
              variant="outline"
              onClick={() => {
                setActionError('')
                setRevokeOpen(true)
              }}
            >
              <LogOut className="h-4 w-4" />
              Cerrar sesiones
            </Button>

            {isOwner && tenant.status !== 'SUSPENDED' && (
              <Button
                variant="destructive"
                onClick={() => {
                  setActionError('')
                  setSuspendReason('')
                  setSuspendOpen(true)
                }}
              >
                <Ban className="h-4 w-4" />
                Suspender
              </Button>
            )}

            {isOwner && tenant.status === 'SUSPENDED' && (
              <Button
                variant="outline"
                onClick={() => {
                  setActionError('')
                  setReactivateOpen(true)
                }}
              >
                <CheckCircle2 className="h-4 w-4" />
                Reactivar
              </Button>
            )}
          </>
        }
      />

      {notice && <Alert tone="success">{notice}</Alert>}
      {error && <Alert tone="danger">{error}</Alert>}

      {impersonateLink && (
        <Alert
          tone="info"
          action={
            <a
              href={impersonateLink}
              target="_blank"
              rel="noopener noreferrer"
              className="inline-flex items-center gap-1 text-xs font-semibold underline"
            >
              Abrir pestaña
              <ExternalLink className="h-3.5 w-3.5" />
            </a>
          }
        >
          Si el navegador bloqueó la ventana emergente de impersonación, usa este enlace directo.
        </Alert>
      )}

      {tenant.status === 'SUSPENDED' && tenant.suspensionReason && (
        <Alert tone="danger">
          <span className="font-semibold">Clínica suspendida:</span> {tenant.suspensionReason}
          {tenant.suspendedAt && (
            <span className="ml-2 text-xs opacity-80">
              ({formatDateTime(tenant.suspendedAt)})
            </span>
          )}
        </Alert>
      )}

      {/* Resumen numérico */}
      <div className="grid grid-cols-2 gap-3 lg:grid-cols-5">
        <Card>
          <p className="text-xs text-muted-foreground">Usuarios</p>
          <p className="mt-1 text-xl font-bold text-foreground">{tenant.usersCount}</p>
        </Card>
        <Card>
          <p className="text-xs text-muted-foreground">Sucursales</p>
          <p className="mt-1 text-xl font-bold text-foreground">{tenant.branchesCount}</p>
        </Card>
        <Card>
          <p className="text-xs text-muted-foreground">Clientes</p>
          <p className="mt-1 text-xl font-bold text-foreground">{tenant.customersCount}</p>
        </Card>
        <Card>
          <p className="text-xs text-muted-foreground">Pacientes</p>
          <p className="mt-1 text-xl font-bold text-foreground">{tenant.patientsCount}</p>
        </Card>
        <Card className="col-span-2 lg:col-span-1">
          <p className="text-xs text-muted-foreground">
            {tenant.trialEndsAt ? 'Fin de prueba' : 'Estado almacenado'}
          </p>
          <p className="mt-1 text-sm font-semibold text-foreground">
            {tenant.trialEndsAt ? formatDate(tenant.trialEndsAt) : tenant.storedStatus}
          </p>
          {tenant.sessionsRevokedAt && (
            <p className="mt-0.5 text-[11px] text-muted-foreground">
              Sesiones cerradas: {formatDateTime(tenant.sessionsRevokedAt)}
            </p>
          )}
        </Card>
      </div>

      {/* Pestañas */}
      <div className="flex flex-wrap gap-1 border-b border-border">
        {tabs.map((t) => {
          const active = tab === t.key
          return (
            <button
              key={t.key}
              type="button"
              onClick={() => setTab(t.key)}
              className={`-mb-px cursor-pointer border-b-2 px-3.5 py-2 text-sm font-medium transition-colors ${
                active
                  ? 'border-primary text-foreground'
                  : 'border-transparent text-muted-foreground hover:text-foreground'
              }`}
            >
              {t.label}
              {t.count !== undefined && (
                <span className="ml-1.5 rounded-full bg-muted px-1.5 py-0.5 text-[11px] text-muted-foreground">
                  {t.count}
                </span>
              )}
            </button>
          )
        })}
      </div>

      {/* Contenido por pestaña */}
      {tab === 'overview' && (
        <div className="grid grid-cols-1 gap-4 lg:grid-cols-3">
          <Card className="lg:col-span-2">
            <h2 className="text-base font-semibold text-foreground">Datos de la clínica</h2>
            <p className="mb-4 text-xs text-muted-foreground">
              Edita la información comercial y notas internas visibles solo para el equipo de
              plataforma.
            </p>
            <form onSubmit={handleSaveEdit} className="space-y-4">
              <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                <Field label="Nombre comercial" htmlFor="ed-name">
                  <Input
                    id="ed-name"
                    required
                    value={editForm.name}
                    onChange={(e) => setEditForm((f) => ({ ...f, name: e.target.value }))}
                  />
                </Field>
                <Field label="RUC" htmlFor="ed-ruc" hint="11 dígitos">
                  <Input
                    id="ed-ruc"
                    maxLength={11}
                    value={editForm.ruc ?? ''}
                    onChange={(e) => setEditForm((f) => ({ ...f, ruc: e.target.value }))}
                  />
                </Field>
                <Field label="Correo de contacto" htmlFor="ed-email">
                  <Input
                    id="ed-email"
                    type="email"
                    value={editForm.contactEmail ?? ''}
                    onChange={(e) => setEditForm((f) => ({ ...f, contactEmail: e.target.value }))}
                  />
                </Field>
                <Field label="Teléfono de contacto" htmlFor="ed-phone">
                  <Input
                    id="ed-phone"
                    value={editForm.contactPhone ?? ''}
                    onChange={(e) => setEditForm((f) => ({ ...f, contactPhone: e.target.value }))}
                  />
                </Field>
              </div>
              <Field label="Notas internas" htmlFor="ed-notes">
                <Textarea
                  id="ed-notes"
                  rows={4}
                  value={editForm.internalNotes ?? ''}
                  onChange={(e) => setEditForm((f) => ({ ...f, internalNotes: e.target.value }))}
                  placeholder="Acuerdos comerciales, contexto de soporte o seguimiento…"
                />
              </Field>
              <div className="flex justify-end">
                <Button type="submit" disabled={savingEdit}>
                  {savingEdit ? (
                    <Loader2 className="h-4 w-4 animate-spin" />
                  ) : (
                    <Save className="h-4 w-4" />
                  )}
                  Guardar datos
                </Button>
              </div>
            </form>
          </Card>

          <Card className="space-y-3">
            <h2 className="text-base font-semibold text-foreground">Acceso de la clínica</h2>
            <dl className="space-y-2 text-sm">
              <div>
                <dt className="text-xs text-muted-foreground">URL de ingreso</dt>
                <dd className="mt-0.5 break-all font-mono text-xs text-foreground">
                  {APP_PUBLIC_URL}/{tenant.slug}/login
                </dd>
              </div>
              <div>
                <dt className="text-xs text-muted-foreground">Identificador interno</dt>
                <dd className="mt-0.5 break-all font-mono text-xs text-muted-foreground">
                  {tenant.id}
                </dd>
              </div>
              <div>
                <dt className="text-xs text-muted-foreground">Schema PostgreSQL</dt>
                <dd className="mt-0.5 font-mono text-xs text-foreground">{tenant.schema}</dd>
              </div>
              <div>
                <dt className="text-xs text-muted-foreground">Estado efectivo / guardado</dt>
                <dd className="mt-0.5 text-xs text-foreground">
                  {tenant.status} / {tenant.storedStatus}
                </dd>
              </div>
            </dl>
          </Card>
        </div>
      )}

      {tab === 'billing' && (
        <div className="space-y-6">
          <ClinicAddonsSection
            tenantId={tenant.id}
            isOwner={isOwner}
            refreshKey={entitlementsVersion}
            onChanged={(msg) => {
              setNotice(msg)
              void loadAll()
            }}
          />

          <PageSection
            title="Historial de suscripciones"
            description="Detalle congelado de cada período contratado o activado manualmente."
          >
            {subscriptions.length === 0 ? (
              <EmptyState
                title="Sin suscripciones registradas"
                description="Esta clínica aún no tiene una suscripción facturada o activada manualmente."
              />
            ) : (
              <div className="overflow-x-auto rounded-lg border border-border bg-card">
                <table className="w-full text-left text-sm">
                  <thead className="border-b border-border bg-muted/50 text-xs uppercase text-muted-foreground">
                    <tr>
                      <th className="px-4 py-3">Plan / Ciclo</th>
                      <th className="px-4 py-3">Estado</th>
                      <th className="px-4 py-3">Importe</th>
                      <th className="px-4 py-3">Vigencia</th>
                      <th className="px-4 py-3">Origen / Detalle</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-border">
                    {subscriptions.map((s) => (
                      <tr key={s.id}>
                        <td className="px-4 py-3">
                          <p className="font-medium text-foreground">{s.planCode}</p>
                          <p className="text-xs text-muted-foreground">
                            {s.cycle === 'Yearly' ? 'Anual' : 'Mensual'}
                          </p>
                        </td>
                        <td className="px-4 py-3">
                          <div className="flex flex-col items-start gap-1">
                            <Badge tone={s.status === 'ACTIVE' ? 'success' : 'neutral'}>
                              {s.status === 'ACTIVE' ? 'Activa' : 'Finalizada'}
                            </Badge>
                            {s.cancelAtPeriodEnd && s.status === 'ACTIVE' && (
                              <Badge tone="warning">Cancela al vencer</Badge>
                            )}
                            {s.endReason && (
                              <span className="text-[11px] text-muted-foreground">
                                Motivo: {s.endReason}
                              </span>
                            )}
                          </div>
                        </td>
                        <td className="px-4 py-3 font-medium text-foreground">
                          {formatMoney(s.price, s.currency)}
                        </td>
                        <td className="px-4 py-3 text-xs text-muted-foreground">
                          <div>Inicio: {formatDate(s.startedAt)}</div>
                          <div>Fin período: {formatDate(s.currentPeriodEnd)}</div>
                          {s.endedAt && <div>Cerrada: {formatDate(s.endedAt)}</div>}
                        </td>
                        <td className="px-4 py-3 text-xs text-muted-foreground">
                          <div className="font-medium text-foreground">
                            {SUBSCRIPTION_SOURCE_LABEL[s.source] ?? s.source}
                          </div>
                          {s.items.length > 0 && (
                            <ul className="mt-1 space-y-0.5">
                              {s.items.map((it) => (
                                <li key={`${s.id}-${it.code}`}>
                                  {it.name}
                                  {it.quantity > 1 ? ` × ${it.quantity}` : ''} ·{' '}
                                  {formatMoney(it.monthly, s.currency)}/mes
                                </li>
                              ))}
                            </ul>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </PageSection>
        </div>
      )}

      {tab === 'users' && (
        <div className="space-y-6">
          <PageSection
            title="Usuarios de la clínica"
            description="Habilita o deshabilita el acceso individual de usuarios en esta clínica."
          >
            {tenant.users.length === 0 ? (
              <EmptyState title="Sin usuarios registrados" />
            ) : (
              <div className="overflow-x-auto rounded-lg border border-border bg-card">
                <table className="w-full text-left text-sm">
                  <thead className="border-b border-border bg-muted/50 text-xs uppercase text-muted-foreground">
                    <tr>
                      <th className="px-4 py-3">Usuario</th>
                      <th className="px-4 py-3">Correo</th>
                      <th className="px-4 py-3">Roles</th>
                      <th className="px-4 py-3">Estado</th>
                      <th className="px-4 py-3 text-right">Acción</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-border">
                    {tenant.users.map((u) => (
                      <tr key={u.id}>
                        <td className="px-4 py-3">
                          <p className="font-medium text-foreground">{u.employeeName}</p>
                          <p className="font-mono text-xs text-muted-foreground">{u.loginEmail}</p>
                        </td>
                        <td className="px-4 py-3 text-muted-foreground">{u.email || '—'}</td>
                        <td className="px-4 py-3">
                          <div className="flex flex-wrap gap-1">
                            {u.roles.map((r) => (
                              <Badge key={r} tone="neutral">
                                {ROLE_LABEL[r] ?? r}
                              </Badge>
                            ))}
                          </div>
                        </td>
                        <td className="px-4 py-3">
                          <Badge tone={u.isActive ? 'success' : 'danger'}>
                            {u.isActive ? 'Habilitado' : 'Deshabilitado'}
                          </Badge>
                        </td>
                        <td className="px-4 py-3 text-right">
                          <Button
                            variant="outline"
                            size="sm"
                            onClick={() => {
                              setActionError('')
                              setToggleUser(u)
                            }}
                          >
                            {u.isActive ? (
                              <>
                                <UserX className="h-3.5 w-3.5" />
                                Deshabilitar
                              </>
                            ) : (
                              <>
                                <UserCheck className="h-3.5 w-3.5" />
                                Habilitar
                              </>
                            )}
                          </Button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </PageSection>

          <PageSection title="Sucursales">
            {tenant.branches.length === 0 ? (
              <EmptyState title="Sin sucursales registradas" />
            ) : (
              <div className="grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-3">
                {tenant.branches.map((b) => (
                  <Card key={b.id} className="flex items-start gap-3">
                    <span className="flex h-9 w-9 shrink-0 items-center justify-center rounded-md bg-muted text-muted-foreground">
                      <Building2 className="h-4 w-4" />
                    </span>
                    <div className="min-w-0">
                      <p className="font-medium text-foreground">{b.name}</p>
                      <p className="text-xs text-muted-foreground">
                        {b.location || 'Sin dirección registrada'}
                      </p>
                    </div>
                  </Card>
                ))}
              </div>
            )}
          </PageSection>
        </div>
      )}

      {tab === 'payments' && (
        <PageSection
          title="Pagos de esta clínica"
          description="Comprobantes emitidos, cobros fallidos y reembolsos registrados."
        >
          {payments.length === 0 ? (
            <EmptyState
              title="Sin pagos registrados"
              description="Los cobros con tarjeta simulada y las activaciones manuales aparecerán aquí."
            />
          ) : (
            <div className="overflow-x-auto rounded-lg border border-border bg-card">
              <table className="w-full text-left text-sm">
                <thead className="border-b border-border bg-muted/50 text-xs uppercase text-muted-foreground">
                  <tr>
                    <th className="px-4 py-3">Fecha</th>
                    <th className="px-4 py-3">Comprobante / Ref.</th>
                    <th className="px-4 py-3">Concepto</th>
                    <th className="px-4 py-3">Método</th>
                    <th className="px-4 py-3">Monto</th>
                    <th className="px-4 py-3">Estado</th>
                    <th className="px-4 py-3 text-right">Acción</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-border">
                  {payments.map((p) => {
                    const pMeta = PAYMENT_STATUS_META[p.status]
                    return (
                      <tr key={p.id}>
                        <td className="px-4 py-3 text-xs text-muted-foreground">
                          {formatDateTime(p.createdAt)}
                        </td>
                        <td className="px-4 py-3">
                          <p className="font-mono text-xs font-medium text-foreground">
                            {p.invoiceNumber || '—'}
                          </p>
                          <p className="font-mono text-[11px] text-muted-foreground">
                            {p.reference}
                          </p>
                        </td>
                        <td className="px-4 py-3 text-xs text-foreground">{p.description}</td>
                        <td className="px-4 py-3 text-xs text-muted-foreground">
                          {PAYMENT_METHOD_LABEL[p.method] ?? p.method}
                          {p.cardLast4 && ` •••• ${p.cardLast4}`}
                        </td>
                        <td className="px-4 py-3 font-medium text-foreground">
                          {formatMoney(p.amount, p.currency)}
                        </td>
                        <td className="px-4 py-3">
                          <Badge tone={pMeta.tone}>{pMeta.label}</Badge>
                          {p.failureReason && (
                            <p className="mt-0.5 text-[11px] text-danger-strong">
                              {p.failureReason}
                            </p>
                          )}
                        </td>
                        <td className="px-4 py-3 text-right">
                          {isOwner && p.status === 'PAID' && (
                            <Button
                              variant="outline"
                              size="sm"
                              onClick={() => {
                                setActionError('')
                                setRefundTarget(p)
                              }}
                            >
                              <RotateCcw className="h-3.5 w-3.5" />
                              Reembolsar
                            </Button>
                          )}
                        </td>
                      </tr>
                    )
                  })}
                </tbody>
              </table>
            </div>
          )}
        </PageSection>
      )}

      {tab === 'audit' && (
        <PageSection
          title="Auditoría de esta clínica"
          description="Últimas 50 acciones realizadas sobre esta empresa."
        >
          {auditLogs.length === 0 ? (
            <EmptyState title="Sin registros de auditoría" />
          ) : (
            <div className="overflow-x-auto rounded-lg border border-border bg-card">
              <table className="w-full text-left text-sm">
                <thead className="border-b border-border bg-muted/50 text-xs uppercase text-muted-foreground">
                  <tr>
                    <th className="px-4 py-3">Fecha</th>
                    <th className="px-4 py-3">Actor</th>
                    <th className="px-4 py-3">Acción</th>
                    <th className="px-4 py-3">Resumen</th>
                    <th className="px-4 py-3 text-right">Detalle</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-border">
                  {auditLogs.map((entry) => (
                    <tr key={entry.id}>
                      <td className="px-4 py-3 text-xs text-muted-foreground whitespace-nowrap">
                        {formatDateTime(entry.createdAt)}
                      </td>
                      <td className="px-4 py-3 text-xs text-foreground">{entry.actorEmail}</td>
                      <td className="px-4 py-3">
                        <code className="rounded bg-muted px-1.5 py-0.5 text-xs text-foreground">
                          {entry.action}
                        </code>
                      </td>
                      <td className="px-4 py-3 text-xs text-foreground">{entry.summary}</td>
                      <td className="px-4 py-3 text-right">
                        {entry.metadata !== null && (
                          <Button
                            variant="ghost"
                            size="sm"
                            onClick={() => setAuditDetail(entry)}
                          >
                            Ver JSON
                          </Button>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </PageSection>
      )}

      {/* Modal: Suspender */}
      <Modal
        open={suspendOpen}
        title="Suspender clínica"
        description="Bloqueará el inicio de sesión y todas las peticiones de la API de esta clínica, cerrando sus sesiones activas."
        onClose={() => !actionBusy && setSuspendOpen(false)}
        maxWidth="max-w-md"
      >
        <form
          onSubmit={(e) => {
            e.preventDefault()
            void runAction(async () => {
              await platformApi.suspendTenant(id, suspendReason.trim())
              setSuspendOpen(false)
            }, 'Clínica suspendida correctamente.')
          }}
          className="space-y-4"
        >
          <Field label="Motivo de suspensión" htmlFor="susp-reason">
            <Textarea
              id="susp-reason"
              required
              rows={3}
              value={suspendReason}
              onChange={(e) => setSuspendReason(e.target.value)}
              placeholder="Ej. Incumplimiento de pago tras vencimiento de plazo"
            />
          </Field>
          {actionError && <Alert tone="danger">{actionError}</Alert>}
          <div className="flex justify-end gap-2">
            <Button variant="outline" disabled={actionBusy} onClick={() => setSuspendOpen(false)}>
              Cancelar
            </Button>
            <Button
              type="submit"
              variant="destructive"
              disabled={actionBusy || !suspendReason.trim()}
            >
              {actionBusy && <Loader2 className="h-4 w-4 animate-spin" />}
              Confirmar suspensión
            </Button>
          </div>
        </form>
      </Modal>

      {/* Confirmación: Reactivar */}
      <ConfirmationDialog
        open={reactivateOpen}
        title="Reactivar clínica"
        description={`Se restaurará «${tenant.name}» a su estado natural (Activa si tiene suscripción vigente, En prueba si la prueba sigue vigente o Vencida si expiró).`}
        confirmLabel="Reactivar"
        busy={actionBusy}
        error={actionError}
        onClose={() => setReactivateOpen(false)}
        onConfirm={() =>
          runAction(async () => {
            await platformApi.reactivateTenant(id)
            setReactivateOpen(false)
          }, 'Clínica reactivada correctamente.')
        }
      />

      {/* Modal: Extender prueba */}
      <Modal
        open={extendOpen}
        title="Extender período de prueba"
        description="Amplía la fecha de fin de prueba (entre 1 y 90 días) y vuelve a habilitar el acceso."
        onClose={() => !actionBusy && setExtendOpen(false)}
        maxWidth="max-w-sm"
      >
        <form
          onSubmit={(e) => {
            e.preventDefault()
            void runAction(async () => {
              await platformApi.extendTrial(id, extendDays)
              setExtendOpen(false)
            }, `Prueba extendida ${extendDays} día(s).`)
          }}
          className="space-y-4"
        >
          <Field label="Días adicionales (1–90)" htmlFor="ext-days">
            <Input
              id="ext-days"
              type="number"
              min={1}
              max={90}
              required
              value={extendDays}
              onChange={(e) => setExtendDays(Number(e.target.value))}
            />
          </Field>
          {actionError && <Alert tone="danger">{actionError}</Alert>}
          <div className="flex justify-end gap-2">
            <Button variant="outline" disabled={actionBusy} onClick={() => setExtendOpen(false)}>
              Cancelar
            </Button>
            <Button type="submit" disabled={actionBusy || extendDays < 1 || extendDays > 90}>
              {actionBusy && <Loader2 className="h-4 w-4 animate-spin" />}
              Extender prueba
            </Button>
          </div>
        </form>
      </Modal>

      {/* Confirmación: Cerrar sesiones */}
      <ConfirmationDialog
        open={revokeOpen}
        title="Cerrar todas las sesiones"
        description={`Todos los usuarios de «${tenant.name}» tendrán que iniciar sesión nuevamente. Las sesiones de soporte (impersonación) no se ven afectadas.`}
        confirmLabel="Cerrar sesiones"
        variant="destructive"
        busy={actionBusy}
        error={actionError}
        onClose={() => setRevokeOpen(false)}
        onConfirm={() =>
          runAction(async () => {
            await platformApi.revokeTenantSessions(id)
            setRevokeOpen(false)
          }, 'Todas las sesiones de la clínica fueron cerradas.')
        }
      />

      {/* Modal: Impersonar */}
      <Modal
        open={impersonateOpen}
        title="Ingresar como soporte (impersonar)"
        description="Genera una sesión temporal de 30 minutos como el administrador principal de esta clínica. El motivo quedará registrado en la auditoría."
        onClose={() => !actionBusy && setImpersonateOpen(false)}
        maxWidth="max-w-md"
      >
        <form onSubmit={handleImpersonate} className="space-y-4">
          <Field label="Motivo de soporte" htmlFor="imp-reason">
            <Textarea
              id="imp-reason"
              required
              rows={3}
              value={impersonateReason}
              onChange={(e) => setImpersonateReason(e.target.value)}
              placeholder="Ej. Revisar configuración de horarios y sucursales por ticket #142"
            />
          </Field>
          {actionError && <Alert tone="danger">{actionError}</Alert>}
          <div className="flex justify-end gap-2">
            <Button
              variant="outline"
              disabled={actionBusy}
              onClick={() => setImpersonateOpen(false)}
            >
              Cancelar
            </Button>
            <Button type="submit" disabled={actionBusy || !impersonateReason.trim()}>
              {actionBusy && <Loader2 className="h-4 w-4 animate-spin" />}
              Abrir panel de la clínica
            </Button>
          </div>
        </form>
      </Modal>

      {/* Confirmación: Habilitar / Deshabilitar usuario */}
      <ConfirmationDialog
        open={toggleUser !== null}
        title={toggleUser?.isActive ? 'Deshabilitar usuario' : 'Habilitar usuario'}
        description={
          toggleUser
            ? toggleUser.isActive
              ? `El usuario «${toggleUser.employeeName}» (${toggleUser.loginEmail}) ya no podrá iniciar sesión en esta clínica.`
              : `El usuario «${toggleUser.employeeName}» (${toggleUser.loginEmail}) volverá a tener acceso a la clínica.`
            : ''
        }
        confirmLabel={toggleUser?.isActive ? 'Deshabilitar' : 'Habilitar'}
        variant={toggleUser?.isActive ? 'destructive' : 'default'}
        busy={actionBusy}
        error={actionError}
        onClose={() => setToggleUser(null)}
        onConfirm={() => {
          if (!toggleUser) return
          const next = !toggleUser.isActive
          return runAction(async () => {
            await platformApi.setTenantUserEnabled(id, toggleUser.id, next)
            setToggleUser(null)
          }, next ? 'Usuario habilitado.' : 'Usuario deshabilitado.')
        }}
      />

      {/* Confirmación: Reembolsar pago */}
      <ConfirmationDialog
        open={refundTarget !== null}
        title="Registrar reembolso"
        description={
          refundTarget
            ? `Se marcará el pago ${refundTarget.invoiceNumber || refundTarget.reference} por ${formatMoney(refundTarget.amount, refundTarget.currency)} como REEMBOLSADO. Esta acción no revierte automáticamente la suscripción.`
            : ''
        }
        confirmLabel="Confirmar reembolso"
        variant="destructive"
        busy={actionBusy}
        error={actionError}
        onClose={() => setRefundTarget(null)}
        onConfirm={() => {
          if (!refundTarget) return
          return runAction(async () => {
            await platformApi.refundPayment(refundTarget.id)
            setRefundTarget(null)
          }, 'Reembolso registrado correctamente.')
        }}
      />

      {/* Modal: Activación manual */}
      <ManualActivationModal
        open={activateOpen}
        tenantId={tenant.id}
        tenantName={tenant.name}
        onClose={() => setActivateOpen(false)}
        onActivated={(p) => {
          setNotice(
            `Clínica activada. Comprobante ${p.invoiceNumber || p.reference} (${formatMoney(p.amount, p.currency)}).`
          )
          setEntitlementsVersion((v) => v + 1)
          void loadAll()
        }}
      />

      {/* Modal: Detalle JSON de auditoría */}
      <Modal
        open={auditDetail !== null}
        title="Detalle del evento"
        description={auditDetail ? `${auditDetail.action} · ${formatDateTime(auditDetail.createdAt)}` : undefined}
        onClose={() => setAuditDetail(null)}
        maxWidth="max-w-xl"
      >
        {auditDetail && (
          <div className="space-y-3">
            <p className="text-sm text-foreground">{auditDetail.summary}</p>
            <pre className="overflow-x-auto rounded-md border border-border bg-muted p-3 text-xs text-foreground">
              {JSON.stringify(auditDetail.metadata, null, 2)}
            </pre>
          </div>
        )}
      </Modal>
    </PageContainer>
  )
}
