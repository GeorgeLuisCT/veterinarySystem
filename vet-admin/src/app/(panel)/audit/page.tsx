'use client'

import Link from 'next/link'
import { useCallback, useEffect, useState } from 'react'
import { Code2 } from 'lucide-react'
import { Modal } from '@/components/ui/Modal'
import {
  Alert,
  Button,
  EmptyState,
  FilterBar,
  Input,
  LoadingState,
  PageContainer,
  PageHeader,
  Pagination,
  Select,
} from '@/components/ui/primitives'
import { getErrorMessage, platformApi } from '@/lib/api'
import { formatDateTime } from '@/lib/format'
import type { AuditLogEntry, PagedResponse, TenantListItem } from '@/lib/types'

const ACTION_PREFIXES = [
  { value: '', label: 'Todas las acciones' },
  { value: 'platform.', label: 'Sesión de plataforma (platform.*)' },
  { value: 'tenant.', label: 'Clínicas (tenant.*)' },
  { value: 'impersonation.', label: 'Impersonación (impersonation.*)' },
  { value: 'user.', label: 'Usuarios de clínica (user.*)' },
  { value: 'plan.', label: 'Planes (plan.*)' },
  { value: 'addon.', label: 'Módulos (addon.*)' },
  { value: 'payment.', label: 'Pagos (payment.*)' },
  { value: 'billing.', label: 'Job de facturación (billing.*)' },
  { value: 'admin.', label: 'Equipo (admin.*)' },
]

export default function AuditPage() {
  const [action, setAction] = useState('')
  const [actorInput, setActorInput] = useState('')
  const [actor, setActor] = useState('')
  const [tenantId, setTenantId] = useState('')
  const [from, setFrom] = useState('')
  const [to, setTo] = useState('')
  const [page, setPage] = useState(1)
  const pageSize = 25

  const [tenants, setTenants] = useState<TenantListItem[]>([])
  const [data, setData] = useState<PagedResponse<AuditLogEntry> | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [selected, setSelected] = useState<AuditLogEntry | null>(null)

  useEffect(() => {
    platformApi
      .listTenants({ page: 1, pageSize: 100, sort: 'name' })
      .then((res) => setTenants(res.items))
      .catch(() => {})
  }, [])

  useEffect(() => {
    const timer = setTimeout(() => {
      setActor(actorInput.trim())
      setPage(1)
    }, 300)
    return () => clearTimeout(timer)
  }, [actorInput])

  const load = useCallback(async () => {
    setLoading(true)
    setError('')
    try {
      setData(
        await platformApi.listAuditLogs({
          action: action || undefined,
          actor: actor || undefined,
          tenantId: tenantId || undefined,
          from: from || undefined,
          to: to || undefined,
          page,
          pageSize,
        })
      )
    } catch (err) {
      setError(getErrorMessage(err, 'No se pudo cargar el registro de auditoría.'))
    } finally {
      setLoading(false)
    }
  }, [action, actor, tenantId, from, to, page])

  useEffect(() => {
    void load()
  }, [load])

  const hasFilters = Boolean(action || actorInput || tenantId || from || to)

  return (
    <PageContainer>
      <PageHeader
        title="Auditoría"
        description="Registro cronológico de acciones del equipo de plataforma, altas públicas y procesos automáticos."
      />

      <FilterBar>
        <Select
          aria-label="Filtrar por acción"
          className="w-full sm:w-52"
          value={action}
          onChange={(e) => {
            setAction(e.target.value)
            setPage(1)
          }}
        >
          {ACTION_PREFIXES.map((opt) => (
            <option key={opt.value} value={opt.value}>
              {opt.label}
            </option>
          ))}
        </Select>

        <Input
          type="search"
          aria-label="Filtrar por actor"
          placeholder="Actor (correo)…"
          className="w-full sm:w-48"
          value={actorInput}
          onChange={(e) => setActorInput(e.target.value)}
        />

        <Select
          aria-label="Filtrar por clínica"
          className="w-full sm:w-48"
          value={tenantId}
          onChange={(e) => {
            setTenantId(e.target.value)
            setPage(1)
          }}
        >
          <option value="">Todas las clínicas</option>
          {tenants.map((t) => (
            <option key={t.id} value={t.id}>
              {t.name}
            </option>
          ))}
        </Select>

        <div className="flex items-center gap-1.5">
          <Input
            type="date"
            aria-label="Desde fecha"
            className="w-36"
            value={from}
            onChange={(e) => {
              setFrom(e.target.value)
              setPage(1)
            }}
          />
          <span className="text-xs text-muted-foreground">a</span>
          <Input
            type="date"
            aria-label="Hasta fecha"
            className="w-36"
            value={to}
            onChange={(e) => {
              setTo(e.target.value)
              setPage(1)
            }}
          />
        </div>

        {hasFilters && (
          <Button
            variant="ghost"
            size="sm"
            onClick={() => {
              setAction('')
              setActorInput('')
              setActor('')
              setTenantId('')
              setFrom('')
              setTo('')
              setPage(1)
            }}
          >
            Limpiar
          </Button>
        )}
      </FilterBar>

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
        <LoadingState label="Cargando eventos de auditoría…" />
      ) : data && data.items.length === 0 ? (
        <EmptyState
          title="Sin eventos registrados"
          description="Prueba ajustando el rango de fechas o los filtros aplicados."
        />
      ) : data ? (
        <>
          <div className="overflow-x-auto rounded-lg border border-border bg-card">
            <table className="w-full text-left text-sm">
              <thead className="border-b border-border bg-muted/50 text-xs uppercase text-muted-foreground">
                <tr>
                  <th className="px-4 py-3">Fecha</th>
                  <th className="px-4 py-3">Actor</th>
                  <th className="px-4 py-3">Acción</th>
                  <th className="px-4 py-3">Clínica</th>
                  <th className="px-4 py-3">Resumen</th>
                  <th className="px-4 py-3">IP</th>
                  <th className="px-4 py-3 text-right">JSON</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-border">
                {data.items.map((entry) => (
                  <tr key={entry.id} className="hover:bg-muted/40">
                    <td className="px-4 py-3 text-xs text-muted-foreground whitespace-nowrap">
                      {formatDateTime(entry.createdAt)}
                    </td>
                    <td className="px-4 py-3 text-xs font-medium text-foreground">
                      {entry.actorEmail}
                    </td>
                    <td className="px-4 py-3">
                      <code className="rounded bg-muted px-1.5 py-0.5 text-xs text-foreground">
                        {entry.action}
                      </code>
                    </td>
                    <td className="px-4 py-3 text-xs">
                      {entry.tenantId ? (
                        <Link
                          href={`/clinics/${entry.tenantId}`}
                          className="font-medium text-primary hover:underline"
                        >
                          {entry.tenantName || entry.tenantId}
                        </Link>
                      ) : (
                        <span className="text-muted-foreground">—</span>
                      )}
                    </td>
                    <td className="px-4 py-3 text-xs text-foreground">{entry.summary}</td>
                    <td className="px-4 py-3 font-mono text-xs text-muted-foreground">
                      {entry.ipAddress || '—'}
                    </td>
                    <td className="px-4 py-3 text-right">
                      <Button
                        variant="ghost"
                        size="icon"
                        aria-label={`Ver detalle JSON del evento ${entry.action}`}
                        onClick={() => setSelected(entry)}
                      >
                        <Code2 className="h-4 w-4" />
                      </Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          <Pagination
            page={data.page}
            pageSize={data.pageSize}
            total={data.total}
            onPageChange={setPage}
          />
        </>
      ) : null}

      <Modal
        open={selected !== null}
        title="Detalle de auditoría"
        description={
          selected ? `${selected.action} · ${formatDateTime(selected.createdAt)}` : undefined
        }
        onClose={() => setSelected(null)}
        maxWidth="max-w-xl"
      >
        {selected && (
          <div className="space-y-3 text-sm">
            <dl className="grid grid-cols-1 gap-2 rounded-md border border-border bg-muted/30 p-3 text-xs sm:grid-cols-2">
              <div>
                <dt className="text-muted-foreground">Actor</dt>
                <dd className="font-medium text-foreground">{selected.actorEmail}</dd>
              </div>
              <div>
                <dt className="text-muted-foreground">IP</dt>
                <dd className="font-mono text-foreground">{selected.ipAddress || '—'}</dd>
              </div>
              <div>
                <dt className="text-muted-foreground">Objetivo</dt>
                <dd className="font-mono text-foreground">
                  {selected.targetType}
                  {selected.targetId ? ` (${selected.targetId})` : ''}
                </dd>
              </div>
              <div>
                <dt className="text-muted-foreground">Clínica</dt>
                <dd className="text-foreground">{selected.tenantName || '—'}</dd>
              </div>
            </dl>

            <div>
              <p className="mb-1 text-xs font-medium text-muted-foreground">Resumen</p>
              <p className="text-sm text-foreground">{selected.summary}</p>
            </div>

            <div>
              <p className="mb-1 text-xs font-medium text-muted-foreground">Metadata JSON</p>
              <pre className="max-h-72 overflow-auto rounded-md border border-border bg-muted p-3 text-xs text-foreground">
                {selected.metadata !== null
                  ? JSON.stringify(selected.metadata, null, 2)
                  : 'null'}
              </pre>
            </div>
          </div>
        )}
      </Modal>
    </PageContainer>
  )
}
