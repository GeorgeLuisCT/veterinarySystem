'use client'

import Link from 'next/link'
import { useCallback, useEffect, useState } from 'react'
import { RotateCcw, Search } from 'lucide-react'
import { useAuth } from '@/components/AuthContext'
import { ConfirmationDialog } from '@/components/ui/Modal'
import {
  Alert,
  Badge,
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
import {
  formatDateTime,
  formatMoney,
  PAYMENT_METHOD_LABEL,
  PAYMENT_STATUS_META,
} from '@/lib/format'
import type { PagedResponse, Payment, PaymentStatus } from '@/lib/types'

export default function PaymentsPage() {
  const { isOwner } = useAuth()

  const [searchInput, setSearchInput] = useState('')
  const [search, setSearch] = useState('')
  const [status, setStatus] = useState('')
  const [page, setPage] = useState(1)
  const pageSize = 25

  const [data, setData] = useState<PagedResponse<Payment> | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const [refundTarget, setRefundTarget] = useState<Payment | null>(null)
  const [refundBusy, setRefundBusy] = useState(false)
  const [refundError, setRefundError] = useState('')

  const load = useCallback(async () => {
    setLoading(true)
    setError('')
    try {
      setData(await platformApi.listPayments({ search, status, page, pageSize }))
    } catch (err) {
      setError(getErrorMessage(err, 'No se pudo cargar el historial de pagos.'))
    } finally {
      setLoading(false)
    }
  }, [search, status, page])

  useEffect(() => {
    void load()
  }, [load])

  useEffect(() => {
    const timer = setTimeout(() => {
      setSearch(searchInput.trim())
      setPage(1)
    }, 300)
    return () => clearTimeout(timer)
  }, [searchInput])

  const confirmRefund = async () => {
    if (!refundTarget) return
    setRefundBusy(true)
    setRefundError('')
    setNotice('')
    try {
      await platformApi.refundPayment(refundTarget.id)
      setNotice(
        `Pago ${refundTarget.invoiceNumber || refundTarget.reference} marcado como reembolsado.`
      )
      setRefundTarget(null)
      await load()
    } catch (err) {
      setRefundError(getErrorMessage(err, 'No se pudo registrar el reembolso.'))
    } finally {
      setRefundBusy(false)
    }
  }

  return (
    <PageContainer>
      <PageHeader
        title="Pagos"
        description="Historial global de cobros con tarjeta simulada, activaciones manuales y reembolsos."
      />

      <FilterBar>
        <div className="relative min-w-[220px] flex-1">
          <Search className="pointer-events-none absolute top-1/2 left-3 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
          <Input
            type="search"
            placeholder="Buscar por comprobante, referencia, clínica o concepto…"
            className="pl-9"
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
            aria-label="Buscar pagos"
          />
        </div>

        <Select
          aria-label="Filtrar por estado de pago"
          className="w-full sm:w-44"
          value={status}
          onChange={(e) => {
            setStatus(e.target.value)
            setPage(1)
          }}
        >
          <option value="">Todos los estados</option>
          {(Object.keys(PAYMENT_STATUS_META) as PaymentStatus[]).map((st) => (
            <option key={st} value={st}>
              {PAYMENT_STATUS_META[st].label}
            </option>
          ))}
        </Select>

        {(searchInput || status) && (
          <Button
            variant="ghost"
            size="sm"
            onClick={() => {
              setSearchInput('')
              setSearch('')
              setStatus('')
              setPage(1)
            }}
          >
            Limpiar
          </Button>
        )}
      </FilterBar>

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
        <LoadingState label="Cargando pagos…" />
      ) : data && data.items.length === 0 ? (
        <EmptyState
          title="No hay pagos para mostrar"
          description="No se encontraron pagos que coincidan con los filtros seleccionados."
        />
      ) : data ? (
        <>
          <div className="overflow-x-auto rounded-lg border border-border bg-card">
            <table className="w-full text-left text-sm">
              <thead className="border-b border-border bg-muted/50 text-xs uppercase text-muted-foreground">
                <tr>
                  <th className="px-4 py-3">Fecha</th>
                  <th className="px-4 py-3">Clínica</th>
                  <th className="px-4 py-3">Comprobante / Ref.</th>
                  <th className="px-4 py-3">Concepto</th>
                  <th className="px-4 py-3">Método</th>
                  <th className="px-4 py-3">Monto</th>
                  <th className="px-4 py-3">Estado</th>
                  {isOwner && <th className="px-4 py-3 text-right">Acción</th>}
                </tr>
              </thead>
              <tbody className="divide-y divide-border">
                {data.items.map((p) => {
                  const meta = PAYMENT_STATUS_META[p.status]
                  return (
                    <tr key={p.id} className="hover:bg-muted/40">
                      <td className="px-4 py-3 text-xs text-muted-foreground whitespace-nowrap">
                        {formatDateTime(p.createdAt)}
                      </td>
                      <td className="px-4 py-3">
                        <Link
                          href={`/clinics/${p.tenantId}`}
                          className="font-medium text-foreground hover:underline"
                        >
                          {p.tenantName || p.tenantId}
                        </Link>
                      </td>
                      <td className="px-4 py-3">
                        <p className="font-mono text-xs font-medium text-foreground">
                          {p.invoiceNumber || '—'}
                        </p>
                        <p className="font-mono text-[11px] text-muted-foreground">{p.reference}</p>
                      </td>
                      <td className="px-4 py-3 text-xs text-foreground">
                        <div>{p.description}</div>
                        <div className="text-muted-foreground">
                          {p.planCode}
                          {p.cycle ? ` · ${p.cycle === 'Yearly' ? 'Anual' : 'Mensual'}` : ''}
                        </div>
                      </td>
                      <td className="px-4 py-3 text-xs text-muted-foreground">
                        {PAYMENT_METHOD_LABEL[p.method] ?? p.method}
                        {p.cardLast4 && ` •••• ${p.cardLast4}`}
                      </td>
                      <td className="px-4 py-3 font-medium text-foreground whitespace-nowrap">
                        {formatMoney(p.amount, p.currency)}
                      </td>
                      <td className="px-4 py-3">
                        <Badge tone={meta.tone}>{meta.label}</Badge>
                        {p.failureReason && (
                          <p className="mt-0.5 text-[11px] text-danger-strong">{p.failureReason}</p>
                        )}
                      </td>
                      {isOwner && (
                        <td className="px-4 py-3 text-right">
                          {p.status === 'PAID' && (
                            <Button
                              variant="outline"
                              size="sm"
                              onClick={() => {
                                setRefundError('')
                                setRefundTarget(p)
                              }}
                            >
                              <RotateCcw className="h-3.5 w-3.5" />
                              Reembolsar
                            </Button>
                          )}
                        </td>
                      )}
                    </tr>
                  )
                })}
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

      <ConfirmationDialog
        open={refundTarget !== null}
        title="Confirmar reembolso"
        description={
          refundTarget ? (
            <div className="space-y-2">
              <p>
                Vas a marcar como <strong>reembolsado</strong> el pago{' '}
                <code className="rounded bg-muted px-1 py-0.5 text-xs">
                  {refundTarget.invoiceNumber || refundTarget.reference}
                </code>{' '}
                de <strong>{refundTarget.tenantName || 'la clínica'}</strong> por{' '}
                <strong>{formatMoney(refundTarget.amount, refundTarget.currency)}</strong>.
              </p>
              <p className="text-xs">
                Esta operación queda registrada en la auditoría y no revierte automáticamente la
                suscripción vigente.
              </p>
            </div>
          ) : (
            ''
          )
        }
        confirmLabel="Confirmar reembolso"
        variant="destructive"
        busy={refundBusy}
        error={refundError}
        onClose={() => setRefundTarget(null)}
        onConfirm={confirmRefund}
      />
    </PageContainer>
  )
}
