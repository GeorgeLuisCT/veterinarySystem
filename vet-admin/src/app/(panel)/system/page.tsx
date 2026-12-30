'use client'

import Link from 'next/link'
import { useCallback, useEffect, useState } from 'react'
import { Database, Play, RefreshCw, Server } from 'lucide-react'
import { useAuth } from '@/components/AuthContext'
import { ConfirmationDialog } from '@/components/ui/Modal'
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
import { getErrorMessage, platformApi } from '@/lib/api'
import { formatDateTime, formatUptime, type StatusTone } from '@/lib/format'
import type { BillingJobResult, SystemStatus } from '@/lib/types'

function migrationTone(status: string): StatusTone {
  const s = status.toLowerCase()
  if (s === 'uptodate') return 'success'
  if (s === 'pending') return 'warning'
  return 'danger'
}

function migrationLabel(status: string): string {
  const s = status.toLowerCase()
  if (s === 'uptodate') return 'Al día'
  if (s === 'pending') return 'Pendiente'
  return status
}

export default function SystemPage() {
  const { isOwner } = useAuth()

  const [data, setData] = useState<SystemStatus | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const [jobConfirmOpen, setJobConfirmOpen] = useState(false)
  const [jobBusy, setJobBusy] = useState(false)
  const [jobError, setJobError] = useState('')
  const [lastManualResult, setLastManualResult] = useState<BillingJobResult | null>(null)

  const load = useCallback(async () => {
    setLoading(true)
    setError('')
    try {
      setData(await platformApi.systemStatus())
    } catch (err) {
      setError(getErrorMessage(err, 'No se pudo consultar el estado del sistema.'))
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    void load()
  }, [load])

  const runJob = async () => {
    setJobBusy(true)
    setJobError('')
    setNotice('')
    try {
      const res = await platformApi.runBillingJob()
      setLastManualResult(res)
      setJobConfirmOpen(false)
      setNotice(
        `Job ejecutado: ${res.trialsExpired} pruebas vencidas, ${res.subscriptionsCancelled} canceladas, ${res.subscriptionsLapsed} impagos, ${res.addonsApplied} bajas aplicadas.`
      )
      await load()
    } catch (err) {
      setJobError(getErrorMessage(err, 'No se pudo ejecutar el job de facturación.'))
    } finally {
      setJobBusy(false)
    }
  }

  return (
    <PageContainer>
      <PageHeader
        title="Estado del sistema"
        description="Salud del backend, conectividad con PostgreSQL, migraciones multi-schema y proceso de facturación."
        actions={
          <Button variant="outline" onClick={() => void load()} disabled={loading}>
            <RefreshCw className={`h-4 w-4 ${loading ? 'animate-spin' : ''}`} />
            Actualizar
          </Button>
        }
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

      {loading && !data ? (
        <LoadingState label="Consultando estado del sistema…" />
      ) : data ? (
        <div className="space-y-6">
          {/* Tarjetas de estado */}
          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
            <Card tone="info">
              <div className="flex items-center justify-between text-xs text-muted-foreground">
                <span>Aplicación</span>
                <Server className="h-4 w-4 text-info" />
              </div>
              <p className="mt-2 text-lg font-bold text-foreground">v{data.version}</p>
              <p className="mt-1 text-xs text-muted-foreground">
                Entorno: <span className="font-medium text-foreground">{data.environment}</span>
              </p>
            </Card>

            <Card tone={data.databaseConnected ? 'success' : 'danger'}>
              <div className="flex items-center justify-between text-xs text-muted-foreground">
                <span>Base de datos</span>
                <Database
                  className={`h-4 w-4 ${data.databaseConnected ? 'text-success' : 'text-destructive'}`}
                />
              </div>
              <div className="mt-2 flex items-center gap-2">
                <Badge tone={data.databaseConnected ? 'success' : 'danger'}>
                  {data.databaseConnected ? 'Conectada' : 'Sin conexión'}
                </Badge>
                <span className="text-xs text-muted-foreground">{data.databaseLatencyMs} ms</span>
              </div>
              <p className="mt-1.5 text-xs text-muted-foreground">
                Migraciones platform: {data.platformAppliedMigrations} aplicadas
                {data.platformPendingMigrations.length > 0 &&
                  ` · ${data.platformPendingMigrations.length} pendientes`}
              </p>
            </Card>

            <Card>
              <p className="text-xs text-muted-foreground">Tiempo activo (uptime)</p>
              <p className="mt-2 text-lg font-bold text-foreground">
                {formatUptime(data.uptimeSeconds)}
              </p>
              <p className="mt-1 text-xs text-muted-foreground">
                Hora servidor: {formatDateTime(data.serverTime)}
              </p>
            </Card>

            <Card>
              <p className="text-xs text-muted-foreground">Configuración de facturación</p>
              <div className="mt-2 flex flex-wrap gap-1.5">
                <Badge tone={data.billingJobEnabled ? 'success' : 'warning'}>
                  Job: {data.billingJobEnabled ? 'Habilitado' : 'Pausado'}
                </Badge>
                <Badge tone={data.simulatedPaymentsEnabled ? 'info' : 'neutral'}>
                  Pagos simulados: {data.simulatedPaymentsEnabled ? 'Sí' : 'No'}
                </Badge>
              </div>
            </Card>
          </div>

          {/* Job de facturación */}
          <Card className="space-y-3">
            <div className="flex flex-wrap items-start justify-between gap-3">
              <div>
                <h2 className="text-base font-semibold text-foreground">Job de facturación</h2>
                <p className="text-xs text-muted-foreground">
                  Vence pruebas gratis, cierra suscripciones canceladas o impagas tras la gracia y
                  aplica bajas programadas de módulos.
                </p>
              </div>
              {isOwner && (
                <Button
                  size="sm"
                  onClick={() => {
                    setJobError('')
                    setJobConfirmOpen(true)
                  }}
                >
                  <Play className="h-3.5 w-3.5" />
                  Ejecutar ahora
                </Button>
              )}
            </div>

            <div className="grid grid-cols-1 gap-3 text-sm sm:grid-cols-5">
              <div className="rounded-md border border-border bg-background p-3 sm:col-span-1">
                <p className="text-xs text-muted-foreground">Última ejecución</p>
                <p className="mt-1 text-xs font-medium text-foreground">
                  {data.billingJobLastRunAt
                    ? formatDateTime(data.billingJobLastRunAt)
                    : 'Sin ejecuciones en este proceso'}
                </p>
              </div>
              {(() => {
                const res = data.billingJobLastResult ?? lastManualResult
                return (
                  <>
                    <div className="rounded-md border border-border bg-background p-3">
                      <p className="text-xs text-muted-foreground">Pruebas vencidas</p>
                      <p className="mt-1 text-lg font-bold text-foreground">
                        {res ? res.trialsExpired : '—'}
                      </p>
                    </div>
                    <div className="rounded-md border border-border bg-background p-3">
                      <p className="text-xs text-muted-foreground">Suscripciones canceladas</p>
                      <p className="mt-1 text-lg font-bold text-foreground">
                        {res ? res.subscriptionsCancelled : '—'}
                      </p>
                    </div>
                    <div className="rounded-md border border-border bg-background p-3">
                      <p className="text-xs text-muted-foreground">Impagos vencidos</p>
                      <p className="mt-1 text-lg font-bold text-foreground">
                        {res ? res.subscriptionsLapsed : '—'}
                      </p>
                    </div>
                    <div className="rounded-md border border-border bg-background p-3">
                      <p className="text-xs text-muted-foreground">Bajas aplicadas</p>
                      <p className="mt-1 text-lg font-bold text-foreground">
                        {res ? res.addonsApplied : '—'}
                      </p>
                    </div>
                  </>
                )
              })()}
            </div>
          </Card>

          {/* Migraciones por clínica */}
          <PageSection
            title="Migraciones por clínica"
            description={
              data.latestTenantMigration
                ? `Última migración esperada en el código: ${data.latestTenantMigration}`
                : 'Estado de migración de cada schema de clínica.'
            }
          >
            {data.tenants.length === 0 ? (
              <EmptyState title="No hay clínicas aprovisionadas" />
            ) : (
              <div className="overflow-x-auto rounded-lg border border-border bg-card">
                <table className="w-full text-left text-sm">
                  <thead className="border-b border-border bg-muted/50 text-xs uppercase text-muted-foreground">
                    <tr>
                      <th className="px-4 py-3">Clínica</th>
                      <th className="px-4 py-3">Schema</th>
                      <th className="px-4 py-3">Última migración aplicada</th>
                      <th className="px-4 py-3">Estado</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-border">
                    {data.tenants.map((t) => (
                      <tr key={t.tenantId} className="hover:bg-muted/40">
                        <td className="px-4 py-3">
                          <Link
                            href={`/clinics/${t.tenantId}`}
                            className="font-medium text-foreground hover:underline"
                          >
                            {t.name}
                          </Link>
                          <p className="font-mono text-xs text-muted-foreground">/{t.slug}</p>
                        </td>
                        <td className="px-4 py-3 font-mono text-xs text-muted-foreground">
                          {t.schema}
                        </td>
                        <td className="px-4 py-3 font-mono text-xs text-foreground">
                          {t.lastMigration || '—'}
                        </td>
                        <td className="px-4 py-3">
                          <Badge tone={migrationTone(t.status)}>{migrationLabel(t.status)}</Badge>
                          {t.error && (
                            <p className="mt-1 text-xs text-danger-strong">{t.error}</p>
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
      ) : null}

      <ConfirmationDialog
        open={jobConfirmOpen}
        title="Ejecutar job de facturación"
        description="Se evaluarán de inmediato las pruebas vencidas, cancelaciones programadas, suscripciones vencidas pasada la gracia y bajas de módulos pendientes. La ejecución quedará auditada."
        confirmLabel="Ejecutar ahora"
        busy={jobBusy}
        error={jobError}
        onClose={() => setJobConfirmOpen(false)}
        onConfirm={runJob}
      />
    </PageContainer>
  )
}
