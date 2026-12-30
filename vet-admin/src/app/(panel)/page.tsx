'use client'

import Link from 'next/link'
import { useCallback, useEffect, useState } from 'react'
import {
  ArrowRight,
  Building2,
  CalendarClock,
  RefreshCw,
  TrendingUp,
  Wallet,
} from 'lucide-react'
import { getErrorMessage, platformApi } from '@/lib/api'
import {
  formatDate,
  formatMoney,
  formatShortDay,
  TENANT_STATUS_META,
} from '@/lib/format'
import type { PlatformDashboard, TenantStatus } from '@/lib/types'
import {
  Alert,
  Badge,
  Button,
  Card,
  EmptyState,
  LoadingState,
  PageContainer,
  PageHeader,
  PageSection,
} from '@/components/ui/primitives'

const STATUS_ORDER: TenantStatus[] = [
  'ACTIVE',
  'TRIAL',
  'EXPIRED',
  'SUSPENDED',
  'CANCELLED',
  'PROVISIONING',
]

export default function DashboardPage() {
  const [data, setData] = useState<PlatformDashboard | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  const load = useCallback(async () => {
    setLoading(true)
    setError('')
    try {
      setData(await platformApi.dashboard())
    } catch (err) {
      setError(getErrorMessage(err, 'No se pudo cargar el resumen de la plataforma.'))
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    void load()
  }, [load])

  const maxSignup = data
    ? Math.max(1, ...data.signupsLast30Days.map((p) => p.count))
    : 1
  const totalLast30 = data
    ? data.signupsLast30Days.reduce((acc, p) => acc + p.count, 0)
    : 0

  return (
    <PageContainer>
      <PageHeader
        title="Resumen de plataforma"
        description="Estado general de las clínicas veterinarias, ingresos recurrentes y vencimientos próximos."
        actions={
          <>
            <Button variant="outline" onClick={() => void load()} disabled={loading}>
              <RefreshCw className={`h-4 w-4 ${loading ? 'animate-spin' : ''}`} />
              Actualizar
            </Button>
            <Link
              href="/clinics"
              className="inline-flex h-9 items-center gap-2 rounded-md border border-primary bg-primary px-3.5 text-sm font-medium text-primary-foreground transition-opacity hover:opacity-90"
            >
              Ver clínicas
              <ArrowRight className="h-4 w-4" />
            </Link>
          </>
        }
      />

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

      {loading && !data ? (
        <LoadingState label="Cargando métricas de la plataforma…" />
      ) : data ? (
        <>
          {/* KPIs principales */}
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 xl:grid-cols-4">
            <Card tone="info">
              <div className="flex items-center justify-between text-xs font-medium text-muted-foreground">
                <span>Clínicas totales</span>
                <Building2 className="h-4 w-4 text-info" />
              </div>
              <p className="mt-2 text-2xl font-bold text-foreground">{data.totalTenants}</p>
              <p className="mt-1 text-xs text-muted-foreground">
                {data.byStatus.ACTIVE ?? 0} activas · {data.byStatus.TRIAL ?? 0} en prueba
              </p>
            </Card>

            <Card tone="success">
              <div className="flex items-center justify-between text-xs font-medium text-muted-foreground">
                <span>MRR estimado</span>
                <Wallet className="h-4 w-4 text-success" />
              </div>
              <p className="mt-2 text-2xl font-bold text-foreground">
                {formatMoney(data.mrr, data.mrrCurrency)}
              </p>
              <p className="mt-1 text-xs text-muted-foreground">
                Suscripciones activas normalizadas a mes
              </p>
            </Card>

            <Card tone="neutral">
              <div className="flex items-center justify-between text-xs font-medium text-muted-foreground">
                <span>Nuevas este mes</span>
                <TrendingUp className="h-4 w-4 text-primary" />
              </div>
              <p className="mt-2 text-2xl font-bold text-foreground">{data.newThisMonth}</p>
              <p className="mt-1 text-xs text-muted-foreground">
                {totalLast30} altas en los últimos 30 días
              </p>
            </Card>

            <Card tone={data.expiringTrials.length > 0 ? 'warning' : 'neutral'}>
              <div className="flex items-center justify-between text-xs font-medium text-muted-foreground">
                <span>Pruebas por vencer (7 días)</span>
                <CalendarClock className="h-4 w-4 text-warning" />
              </div>
              <p className="mt-2 text-2xl font-bold text-foreground">
                {data.expiringTrials.length}
              </p>
              <p className="mt-1 text-xs text-muted-foreground">
                {data.byStatus.EXPIRED ?? 0} vencidas · {data.byStatus.SUSPENDED ?? 0} suspendidas
              </p>
            </Card>
          </div>

          {/* Desglose por estado y plan */}
          <div className="grid grid-cols-1 gap-4 lg:grid-cols-2">
            <Card>
              <h2 className="text-base font-semibold text-foreground">Clínicas por estado</h2>
              <p className="mt-0.5 text-xs text-muted-foreground">
                Estado efectivo (incluye pruebas vencidas como vencidas).
              </p>
              <div className="mt-4 grid grid-cols-2 gap-2.5 sm:grid-cols-3">
                {STATUS_ORDER.map((st) => {
                  const meta = TENANT_STATUS_META[st]
                  const count = data.byStatus[st] ?? 0
                  return (
                    <Link
                      key={st}
                      href={`/clinics?status=${st}`}
                      className="flex items-center justify-between rounded-md border border-border bg-background px-3 py-2.5 transition-colors hover:bg-muted"
                    >
                      <Badge tone={meta.tone}>{meta.label}</Badge>
                      <span className="text-base font-bold text-foreground">{count}</span>
                    </Link>
                  )
                })}
              </div>
            </Card>

            <Card>
              <h2 className="text-base font-semibold text-foreground">Distribución por plan</h2>
              <p className="mt-0.5 text-xs text-muted-foreground">
                Cantidad de clínicas asignadas a cada código de plan.
              </p>
              <div className="mt-4 space-y-2.5">
                {Object.keys(data.byPlan).length === 0 ? (
                  <p className="text-sm text-muted-foreground">Sin datos de planes todavía.</p>
                ) : (
                  Object.entries(data.byPlan)
                    .sort((a, b) => b[1] - a[1])
                    .map(([planCode, count]) => {
                      const pct =
                        data.totalTenants > 0 ? Math.round((count / data.totalTenants) * 100) : 0
                      return (
                        <div key={planCode} className="space-y-1">
                          <div className="flex items-center justify-between text-sm">
                            <span className="font-medium text-foreground">{planCode}</span>
                            <span className="text-xs text-muted-foreground">
                              {count} {count === 1 ? 'clínica' : 'clínicas'} ({pct} %)
                            </span>
                          </div>
                          <div className="h-2 w-full rounded-full bg-muted">
                            <div
                              className="h-2 rounded-full bg-primary"
                              style={{ width: `${Math.max(4, pct)}%` }}
                            />
                          </div>
                        </div>
                      )
                    })
                )}
              </div>
            </Card>
          </div>

          {/* Gráfico simple de altas en los últimos 30 días */}
          <Card>
            <div className="flex flex-wrap items-baseline justify-between gap-2">
              <div>
                <h2 className="text-base font-semibold text-foreground">
                  Altas de los últimos 30 días
                </h2>
                <p className="text-xs text-muted-foreground">
                  Total del período: {totalLast30}{' '}
                  {totalLast30 === 1 ? 'nueva clínica' : 'nuevas clínicas'}
                </p>
              </div>
              {data.signupsLast30Days.length > 0 && (
                <span className="text-xs text-muted-foreground">
                  {formatShortDay(data.signupsLast30Days[0].date)} –{' '}
                  {formatShortDay(data.signupsLast30Days[data.signupsLast30Days.length - 1].date)}
                </span>
              )}
            </div>

            <div
              className="mt-4 flex h-36 items-end gap-1 rounded-md border border-border bg-background px-3 pt-4 pb-2"
              role="img"
              aria-label={`Gráfico de barras con ${totalLast30} altas en los últimos 30 días`}
            >
              {data.signupsLast30Days.map((point) => {
                const heightPct = point.count === 0 ? 4 : Math.max(14, (point.count / maxSignup) * 100)
                return (
                  <div
                    key={point.date}
                    title={`${formatShortDay(point.date)}: ${point.count}`}
                    className="group relative flex h-full flex-1 flex-col items-center justify-end"
                  >
                    <div
                      className={`w-full rounded-t-sm transition-opacity ${
                        point.count > 0 ? 'bg-primary group-hover:opacity-80' : 'bg-muted'
                      }`}
                      style={{ height: `${heightPct}%` }}
                    />
                  </div>
                )
              })}
            </div>
            {data.signupsLast30Days.length > 0 && (
              <div className="mt-1.5 flex justify-between text-[11px] text-muted-foreground">
                <span>{formatShortDay(data.signupsLast30Days[0].date)}</span>
                <span>
                  {formatShortDay(
                    data.signupsLast30Days[Math.floor(data.signupsLast30Days.length / 2)].date
                  )}
                </span>
                <span>
                  {formatShortDay(data.signupsLast30Days[data.signupsLast30Days.length - 1].date)}
                </span>
              </div>
            )}
          </Card>

          {/* Pruebas que vencen en 7 días */}
          <PageSection
            title="Pruebas que vencen en los próximos 7 días"
            description="Clínicas en período de prueba que conviene contactar antes del vencimiento."
          >
            {data.expiringTrials.length === 0 ? (
              <EmptyState
                title="Sin pruebas próximas a vencer"
                description="No hay clínicas en período de prueba que venzan durante los próximos 7 días."
              />
            ) : (
              <div className="overflow-x-auto rounded-lg border border-border bg-card">
                <table className="w-full text-left text-sm">
                  <thead className="border-b border-border bg-muted/50 text-xs uppercase text-muted-foreground">
                    <tr>
                      <th className="px-4 py-3">Clínica</th>
                      <th className="px-4 py-3">Correo de contacto</th>
                      <th className="px-4 py-3">Vence el</th>
                      <th className="px-4 py-3">Restante</th>
                      <th className="px-4 py-3 text-right">Acción</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-border">
                    {data.expiringTrials.map((item) => (
                      <tr key={item.id} className="hover:bg-muted/40">
                        <td className="px-4 py-3">
                          <Link
                            href={`/clinics/${item.id}`}
                            className="font-medium text-foreground hover:underline"
                          >
                            {item.name}
                          </Link>
                          <p className="text-xs text-muted-foreground">/{item.slug}</p>
                        </td>
                        <td className="px-4 py-3 text-muted-foreground">
                          {item.contactEmail || '—'}
                        </td>
                        <td className="px-4 py-3 text-muted-foreground">
                          {formatDate(item.trialEndsAt)}
                        </td>
                        <td className="px-4 py-3">
                          <Badge tone={item.daysLeft <= 2 ? 'danger' : 'warning'}>
                            {item.daysLeft <= 0
                              ? 'Hoy'
                              : `${item.daysLeft} ${item.daysLeft === 1 ? 'día' : 'días'}`}
                          </Badge>
                        </td>
                        <td className="px-4 py-3 text-right">
                          <Link
                            href={`/clinics/${item.id}`}
                            className="text-xs font-medium text-primary hover:underline"
                          >
                            Ver ficha
                          </Link>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </PageSection>

          {/* Últimas altas */}
          <PageSection
            title="Últimas altas"
            description="Clínicas registradas recientemente en la plataforma."
          >
            {data.recentSignups.length === 0 ? (
              <EmptyState title="Aún no hay clínicas registradas" />
            ) : (
              <div className="overflow-x-auto rounded-lg border border-border bg-card">
                <table className="w-full text-left text-sm">
                  <thead className="border-b border-border bg-muted/50 text-xs uppercase text-muted-foreground">
                    <tr>
                      <th className="px-4 py-3">Clínica</th>
                      <th className="px-4 py-3">Estado</th>
                      <th className="px-4 py-3">Contacto</th>
                      <th className="px-4 py-3">Uso</th>
                      <th className="px-4 py-3">Registro</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-border">
                    {data.recentSignups.map((t) => {
                      const meta = TENANT_STATUS_META[t.status]
                      return (
                        <tr key={t.id} className="hover:bg-muted/40">
                          <td className="px-4 py-3">
                            <Link
                              href={`/clinics/${t.id}`}
                              className="font-medium text-foreground hover:underline"
                            >
                              {t.name}
                            </Link>
                            <p className="text-xs text-muted-foreground">/{t.slug}</p>
                          </td>
                          <td className="px-4 py-3">
                            <Badge tone={meta.tone}>{meta.label}</Badge>
                          </td>
                          <td className="px-4 py-3 text-xs text-muted-foreground">
                            <div>{t.contactEmail || '—'}</div>
                            {t.contactPhone && <div>{t.contactPhone}</div>}
                          </td>
                          <td className="px-4 py-3 text-xs text-muted-foreground">
                            {t.usersCount} usr · {t.branchesCount} sed · {t.patientsCount} pac
                          </td>
                          <td className="px-4 py-3 text-xs text-muted-foreground">
                            {formatDate(t.createdAt)}
                          </td>
                        </tr>
                      )
                    })}
                  </tbody>
                </table>
              </div>
            )}
          </PageSection>
        </>
      ) : null}
    </PageContainer>
  )
}
