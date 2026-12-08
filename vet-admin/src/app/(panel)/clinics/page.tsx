'use client'

import { Suspense, useCallback, useEffect, useState, type FormEvent } from 'react'
import { useRouter, useSearchParams } from 'next/navigation'
import { Loader2, Plus, Search } from 'lucide-react'
import { getErrorMessage, platformApi } from '@/lib/api'
import { formatDate, TENANT_STATUS_META } from '@/lib/format'
import type { CreateTenantInput, PagedResponse, TenantListItem, TenantStatus } from '@/lib/types'
import { Modal } from '@/components/ui/Modal'
import {
  Alert,
  Badge,
  Button,
  EmptyState,
  Field,
  FilterBar,
  Input,
  LoadingState,
  PageContainer,
  PageHeader,
  Pagination,
  Select,
} from '@/components/ui/primitives'

const INITIAL_CREATE: CreateTenantInput = {
  slug: '',
  name: '',
  adminUsername: 'admin',
  adminPassword: '',
  adminEmail: '',
  contactPhone: '',
  ruc: '',
  branchName: 'Sede Principal',
  branchLocation: '',
  startActive: false,
}

function slugify(value: string): string {
  return value
    .toLowerCase()
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .replace(/[^a-z0-9-]+/g, '-')
    .replace(/^-+|-+$/g, '')
    .slice(0, 40)
}

function ClinicsPageInner() {
  const router = useRouter()
  const searchParams = useSearchParams()

  const [searchInput, setSearchInput] = useState(searchParams.get('search') ?? '')
  const [search, setSearch] = useState(searchParams.get('search') ?? '')
  const [status, setStatus] = useState(searchParams.get('status') ?? '')
  const [sort, setSort] = useState(searchParams.get('sort') ?? '')
  const [page, setPage] = useState(1)
  const pageSize = 20

  const [data, setData] = useState<PagedResponse<TenantListItem> | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')

  // Alta manual
  const [createOpen, setCreateOpen] = useState(false)
  const [form, setForm] = useState<CreateTenantInput>(INITIAL_CREATE)
  const [slugTouched, setSlugTouched] = useState(false)
  const [creating, setCreating] = useState(false)
  const [createError, setCreateError] = useState('')

  const load = useCallback(async () => {
    setLoading(true)
    setError('')
    try {
      const res = await platformApi.listTenants({ search, status, sort, page, pageSize })
      setData(res)
    } catch (err) {
      setError(getErrorMessage(err, 'No se pudo cargar la lista de clínicas.'))
    } finally {
      setLoading(false)
    }
  }, [search, status, sort, page])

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

  const openCreate = () => {
    setForm(INITIAL_CREATE)
    setSlugTouched(false)
    setCreateError('')
    setCreateOpen(true)
  }

  const handleCreate = async (e: FormEvent) => {
    e.preventDefault()
    setCreateError('')
    setCreating(true)
    try {
      const created = await platformApi.createTenant({
        ...form,
        slug: form.slug.trim().toLowerCase(),
        name: form.name.trim(),
        adminUsername: form.adminUsername.trim(),
        adminEmail: form.adminEmail?.trim() || undefined,
        contactPhone: form.contactPhone?.trim() || undefined,
        ruc: form.ruc?.trim() || undefined,
        branchName: form.branchName?.trim() || undefined,
        branchLocation: form.branchLocation?.trim() || undefined,
      })
      setCreateOpen(false)
      router.push(`/clinics/${created.id}`)
    } catch (err) {
      setCreateError(getErrorMessage(err, 'No se pudo crear la clínica.'))
      setCreating(false)
    }
  }

  return (
    <PageContainer>
      <PageHeader
        title="Clínicas"
        description="Directorio de empresas registradas en Gaedet Vet. Haz clic en una clínica para administrar su cuenta."
        actions={
          <Button onClick={openCreate}>
            <Plus className="h-4 w-4" />
            Nueva clínica
          </Button>
        }
      />

      <FilterBar>
        <div className="relative min-w-[220px] flex-1">
          <Search className="pointer-events-none absolute top-1/2 left-3 h-4 w-4 -translate-y-1/2 text-muted-foreground" />
          <Input
            type="search"
            placeholder="Buscar por nombre, slug, correo o RUC…"
            className="pl-9"
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
            aria-label="Buscar clínica"
          />
        </div>

        <Select
          aria-label="Filtrar por estado"
          className="w-full sm:w-44"
          value={status}
          onChange={(e) => {
            setStatus(e.target.value)
            setPage(1)
          }}
        >
          <option value="">Todos los estados</option>
          {(Object.keys(TENANT_STATUS_META) as TenantStatus[]).map((st) => (
            <option key={st} value={st}>
              {TENANT_STATUS_META[st].label}
            </option>
          ))}
        </Select>

        <Select
          aria-label="Ordenar resultados"
          className="w-full sm:w-48"
          value={sort}
          onChange={(e) => {
            setSort(e.target.value)
            setPage(1)
          }}
        >
          <option value="">Más recientes primero</option>
          <option value="oldest">Más antiguas primero</option>
          <option value="name">Nombre (A–Z)</option>
          <option value="trial">Prueba por vencer</option>
        </Select>

        {(searchInput || status || sort) && (
          <Button
            variant="ghost"
            size="sm"
            onClick={() => {
              setSearchInput('')
              setSearch('')
              setStatus('')
              setSort('')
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
        <LoadingState label="Cargando clínicas…" />
      ) : data && data.items.length === 0 ? (
        <EmptyState
          title="No se encontraron clínicas"
          description="Prueba ajustando los filtros de búsqueda o registra una nueva clínica manualmente."
          action={
            <Button variant="outline" onClick={openCreate}>
              <Plus className="h-4 w-4" />
              Nueva clínica
            </Button>
          }
        />
      ) : data ? (
        <>
          <div className="overflow-x-auto rounded-lg border border-border bg-card">
            <table className="w-full text-left text-sm">
              <thead className="border-b border-border bg-muted/50 text-xs uppercase text-muted-foreground">
                <tr>
                  <th className="px-4 py-3">Clínica</th>
                  <th className="px-4 py-3">Estado</th>
                  <th className="px-4 py-3">Contacto / RUC</th>
                  <th className="px-4 py-3">Actividad</th>
                  <th className="px-4 py-3">Registro</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-border">
                {data.items.map((t) => {
                  const meta = TENANT_STATUS_META[t.status]
                  return (
                    <tr
                      key={t.id}
                      onClick={() => router.push(`/clinics/${t.id}`)}
                      className="cursor-pointer transition-colors hover:bg-muted/40"
                    >
                      <td className="px-4 py-3">
                        <p className="font-medium text-foreground">{t.name}</p>
                        <p className="font-mono text-xs text-muted-foreground">
                          /{t.slug} · {t.schema}
                        </p>
                      </td>
                      <td className="px-4 py-3">
                        <div className="flex flex-col items-start gap-1">
                          <Badge tone={meta.tone}>{meta.label}</Badge>
                          {t.trialEndsAt && (t.status === 'TRIAL' || t.status === 'EXPIRED') && (
                            <span className="text-[11px] text-muted-foreground">
                              Prueba: {formatDate(t.trialEndsAt)}
                            </span>
                          )}
                        </div>
                      </td>
                      <td className="px-4 py-3 text-xs text-muted-foreground">
                        <div>{t.contactEmail || '—'}</div>
                        <div>
                          {[t.contactPhone, t.ruc ? `RUC ${t.ruc}` : null]
                            .filter(Boolean)
                            .join(' · ') || ''}
                        </div>
                      </td>
                      <td className="px-4 py-3 text-xs text-muted-foreground">
                        <div>
                          {t.usersCount} {t.usersCount === 1 ? 'usuario' : 'usuarios'} ·{' '}
                          {t.branchesCount} {t.branchesCount === 1 ? 'sede' : 'sedes'}
                        </div>
                        <div>
                          {t.customersCount} clientes · {t.patientsCount} pacientes
                        </div>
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

          <Pagination
            page={data.page}
            pageSize={data.pageSize}
            total={data.total}
            onPageChange={setPage}
          />
        </>
      ) : null}

      <Modal
        open={createOpen}
        title="Nueva clínica"
        description="Aprovisiona un nuevo schema aislado y crea su usuario administrador inicial."
        onClose={() => !creating && setCreateOpen(false)}
        maxWidth="max-w-xl"
      >
        <form onSubmit={handleCreate} className="space-y-4">
          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
            <Field label="Nombre de la clínica" htmlFor="c-name">
              <Input
                id="c-name"
                required
                value={form.name}
                placeholder="Clínica Veterinaria San Marcos"
                onChange={(e) => {
                  const name = e.target.value
                  setForm((f) => ({
                    ...f,
                    name,
                    slug: slugTouched ? f.slug : slugify(name),
                  }))
                }}
              />
            </Field>
            <Field label="Slug (URL)" htmlFor="c-slug" hint="solo minúsculas y guiones">
              <Input
                id="c-slug"
                required
                value={form.slug}
                placeholder="san-marcos"
                onChange={(e) => {
                  setSlugTouched(true)
                  setForm((f) => ({ ...f, slug: e.target.value.toLowerCase() }))
                }}
              />
            </Field>
            <Field label="Usuario administrador" htmlFor="c-user">
              <Input
                id="c-user"
                required
                value={form.adminUsername}
                onChange={(e) => setForm((f) => ({ ...f, adminUsername: e.target.value }))}
              />
            </Field>
            <Field label="Contraseña inicial" htmlFor="c-pass" hint="mín. 10 caracteres">
              <Input
                id="c-pass"
                type="password"
                required
                minLength={10}
                value={form.adminPassword}
                onChange={(e) => setForm((f) => ({ ...f, adminPassword: e.target.value }))}
              />
            </Field>
            <Field label="Correo de contacto" htmlFor="c-email">
              <Input
                id="c-email"
                type="email"
                value={form.adminEmail ?? ''}
                placeholder="admin@clinica.pe"
                onChange={(e) => setForm((f) => ({ ...f, adminEmail: e.target.value }))}
              />
            </Field>
            <Field label="Teléfono" htmlFor="c-phone">
              <Input
                id="c-phone"
                value={form.contactPhone ?? ''}
                placeholder="999888777"
                onChange={(e) => setForm((f) => ({ ...f, contactPhone: e.target.value }))}
              />
            </Field>
            <Field label="RUC" htmlFor="c-ruc" hint="opcional, 11 dígitos">
              <Input
                id="c-ruc"
                maxLength={11}
                value={form.ruc ?? ''}
                placeholder="20123456789"
                onChange={(e) => setForm((f) => ({ ...f, ruc: e.target.value }))}
              />
            </Field>
            <Field label="Sede inicial" htmlFor="c-branch">
              <Input
                id="c-branch"
                value={form.branchName ?? ''}
                onChange={(e) => setForm((f) => ({ ...f, branchName: e.target.value }))}
              />
            </Field>
            <Field label="Dirección de la sede" htmlFor="c-loc" className="sm:col-span-2">
              <Input
                id="c-loc"
                value={form.branchLocation ?? ''}
                placeholder="Av. Principal 123, Lima"
                onChange={(e) => setForm((f) => ({ ...f, branchLocation: e.target.value }))}
              />
            </Field>
          </div>

          <label className="flex cursor-pointer items-center gap-2 text-sm text-foreground">
            <input
              type="checkbox"
              checked={Boolean(form.startActive)}
              onChange={(e) => setForm((f) => ({ ...f, startActive: e.target.checked }))}
            />
            Iniciar directamente como Activa (en lugar de prueba gratis de 14 días)
          </label>

          {createError && <Alert tone="danger">{createError}</Alert>}

          <div className="flex justify-end gap-2 pt-2">
            <Button variant="outline" disabled={creating} onClick={() => setCreateOpen(false)}>
              Cancelar
            </Button>
            <Button type="submit" disabled={creating}>
              {creating && <Loader2 className="h-4 w-4 animate-spin" />}
              {creating ? 'Aprovisionando…' : 'Crear clínica'}
            </Button>
          </div>
        </form>
      </Modal>
    </PageContainer>
  )
}

export default function ClinicsPage() {
  return (
    <Suspense fallback={<PageContainer><LoadingState label="Cargando clínicas…" /></PageContainer>}>
      <ClinicsPageInner />
    </Suspense>
  )
}
