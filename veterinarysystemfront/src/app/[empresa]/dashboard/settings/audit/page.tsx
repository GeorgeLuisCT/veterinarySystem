"use client";

import * as React from "react";
import type { ColumnDef } from "@tanstack/react-table";
import { RotateCw, UserCog } from "lucide-react";

import DashboardLayoutSection from "@/app/[empresa]/dashboard/dashboard-layout-section";
import DataTable from "@/components/data-table";
import { FloatingLabelDateInput } from "@/components/floating-label-date-input";
import { FloatingLabelSelect } from "@/components/floating-label-select";
import { FilterBar } from "@/components/page/filter-bar";
import { PageContainer } from "@/components/page/page-container";
import { PageHeader } from "@/components/page/page-header";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { SETTINGS_URL } from "@/config/settings";
import { useUser } from "@/context/user-context";
import { getAaxiosErrorMessage } from "@/helpers/error";
import AuditService, { type AuditCatalog, type AuditLogEntry } from "@/services/audit-service";
import type { PaginatedResponse } from "@/types/paginated-response";

const EMPTY: PaginatedResponse<AuditLogEntry> = { content: [], totalPages: 0, totalElements: 0, pageSize: 20, currentPage: 0 };
const ALL = "__all__";

/**
 * Registro de actividad (ADR 0003 §7): quién hizo qué y cuándo. Solo lectura: la tabla es de anexado en la base
 * y nadie puede corregir ni borrar una fila. Las fechas se muestran en la zona horaria de la sucursal elegida.
 */
export default function AuditSettingsPage() {
  const { userInfo } = useUser();
  const branchNames = React.useMemo(
    () => new Map((userInfo?.branches ?? []).map((b) => [b.id, b.name])),
    [userInfo?.branches]
  );
  // `occurredAt` ya llega como hora de pared de la sucursal (el cliente de API convierte el UTC, ver lib/instants.ts).
  const format = React.useMemo(
    () => new Intl.DateTimeFormat("es-PE", { dateStyle: "short", timeStyle: "medium" }),
    []
  );

  const [catalog, setCatalog] = React.useState<AuditCatalog | null>(null);
  const [pageData, setPageData] = React.useState<PaginatedResponse<AuditLogEntry>>(EMPTY);
  const [loading, setLoading] = React.useState(false);
  const [error, setError] = React.useState<string | null>(null);
  const [pageIndex, setPageIndex] = React.useState(0);
  const [pageSize, setPageSize] = React.useState(20);
  const [from, setFrom] = React.useState("");
  const [to, setTo] = React.useState("");
  const [category, setCategory] = React.useState(ALL);
  const [event, setEvent] = React.useState(ALL);
  const [q, setQ] = React.useState("");
  const [detail, setDetail] = React.useState<AuditLogEntry | null>(null);

  React.useEffect(() => {
    AuditService.catalog().then(setCatalog).catch(() => setCatalog(null));
  }, []);

  const load = React.useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      setPageData(
        await AuditService.list({
          from: from.slice(0, 10) || undefined,
          to: to.slice(0, 10) || undefined,
          category: category === ALL ? undefined : category,
          event: event === ALL ? undefined : event,
          q: q || undefined,
          page: pageIndex,
          size: pageSize,
        })
      );
    } catch (e) {
      setError(getAaxiosErrorMessage(e) || "No pudimos cargar el registro de actividad.");
    } finally {
      setLoading(false);
    }
  }, [from, to, category, event, q, pageIndex, pageSize]);

  React.useEffect(() => {
    void load();
  }, [load]);

  const categoryOptions = React.useMemo(
    () => [
      { value: ALL, label: "Todas las categorías" },
      ...Object.entries(catalog?.categories ?? {}).map(([value, label]) => ({ value, label })),
    ],
    [catalog]
  );
  const eventOptions = React.useMemo(
    () => [
      { value: ALL, label: "Todos los eventos" },
      ...(catalog?.events ?? [])
        .filter((e) => category === ALL || e.category === category)
        .map((e) => ({ value: e.code, label: e.label })),
    ],
    [catalog, category]
  );

  const resetPage = <T,>(setter: (v: T) => void) => (v: T) => {
    setPageIndex(0);
    setter(v);
  };

  const columns: ColumnDef<AuditLogEntry>[] = React.useMemo(
    () => [
      {
        id: "when",
        header: "Fecha y hora",
        cell: ({ row }) => <span className="whitespace-nowrap tabular-nums">{format.format(new Date(row.original.occurredAt))}</span>,
      },
      {
        id: "event",
        header: "Evento",
        cell: ({ row }) => (
          <div className="flex flex-col gap-1">
            <span className="font-medium">{row.original.eventLabel}</span>
            <Badge variant="outline" className="w-fit">
              {catalog?.categories[row.original.category] ?? row.original.category}
            </Badge>
          </div>
        ),
      },
      { accessorKey: "summary", header: "Detalle", cell: ({ row }) => <span className="line-clamp-2">{row.original.summary}</span> },
      {
        id: "actor",
        header: "Quién",
        cell: ({ row }) => (
          <div className="flex flex-col">
            <span className="break-all">{row.original.actorEmail ?? "Sistema"}</span>
            {row.original.impersonatedBy && (
              <span className="flex items-center gap-1 text-xs text-muted-foreground">
                <UserCog className="h-3.5 w-3.5" aria-hidden="true" /> Soporte: {row.original.impersonatedBy}
              </span>
            )}
          </div>
        ),
      },
      {
        id: "branch",
        header: "Sucursal",
        cell: ({ row }) =>
          row.original.branchId ? branchNames.get(row.original.branchId) ?? `#${row.original.branchId}` : "—",
      },
    ],
    [format, catalog, branchNames]
  );

  return (
    <DashboardLayoutSection>
      <PageContainer>
        <PageHeader
          backHref={SETTINGS_URL}
          backLabel="Configuración"
          title="Registro de actividad"
          description="Quién hizo qué y cuándo: dinero, accesos, usuarios y datos de clientes. No se puede editar ni borrar."
        />

        <FilterBar aria-label="Filtros del registro">
          <FloatingLabelDateInput id="audit-from" label="Desde" mode="date" value={from} onChange={resetPage(setFrom)} />
          <FloatingLabelDateInput id="audit-to" label="Hasta" mode="date" value={to} onChange={resetPage(setTo)} />
          <FloatingLabelSelect
            id="audit-category"
            label="Categoría"
            value={category}
            options={categoryOptions}
            onValueChange={(v) => {
              setPageIndex(0);
              setCategory(v || ALL);
              setEvent(ALL);
            }}
            className="w-56"
          />
          <FloatingLabelSelect
            id="audit-event"
            label="Evento"
            value={event}
            options={eventOptions}
            onValueChange={(v) => resetPage(setEvent)(v || ALL)}
            className="w-64"
          />
          {(from || to || category !== ALL || event !== ALL) && (
            <Button
              variant="ghost"
              onClick={() => {
                setPageIndex(0);
                setFrom("");
                setTo("");
                setCategory(ALL);
                setEvent(ALL);
              }}
            >
              Limpiar filtros
            </Button>
          )}
        </FilterBar>

        {error ? (
          <div className="flex flex-col items-start gap-3 rounded-lg border bg-card p-4">
            <p className="text-sm text-destructive" role="alert">{error}</p>
            <Button variant="outline" onClick={() => void load()}>
              <RotateCw className="mr-2 h-4 w-4" aria-hidden="true" /> Reintentar
            </Button>
          </div>
        ) : (
          <DataTable<AuditLogEntry>
            pageData={pageData}
            columns={columns}
            loading={loading}
            pageIndex={pageIndex}
            pageSize={pageSize}
            onPageIndexChange={setPageIndex}
            onPageSizeChange={(size) => {
              setPageIndex(0);
              setPageSize(size);
            }}
            onSearch={(text) => resetPage(setQ)(text.trim())}
            searchPlaceholder="Buscar por detalle o correo..."
            getRowKey={(row) => row.id}
            onRowClick={setDetail}
            emptyState={<span className="text-muted-foreground">No hay actividad con estos filtros.</span>}
          />
        )}

        <Dialog open={!!detail} onOpenChange={(open) => !open && setDetail(null)}>
          <DialogContent className="max-h-[90vh] overflow-y-auto sm:max-w-2xl">
            <DialogHeader>
              <DialogTitle>{detail?.eventLabel}</DialogTitle>
              <DialogDescription>{detail?.summary}</DialogDescription>
            </DialogHeader>
            {detail && (
              <div className="space-y-4 text-sm">
                <dl className="grid grid-cols-1 gap-x-6 gap-y-2 sm:grid-cols-2">
                  <div>
                    <dt className="text-muted-foreground">Fecha y hora</dt>
                    <dd className="tabular-nums">{format.format(new Date(detail.occurredAt))}</dd>
                  </div>
                  <div>
                    <dt className="text-muted-foreground">Quién</dt>
                    <dd className="break-all">{detail.actorEmail ?? "Sistema"}</dd>
                  </div>
                  {detail.impersonatedBy && (
                    <div>
                      <dt className="text-muted-foreground">Soporte de la plataforma</dt>
                      <dd className="break-all">{detail.impersonatedBy}</dd>
                    </div>
                  )}
                  <div>
                    <dt className="text-muted-foreground">Desde la IP</dt>
                    <dd>{detail.ip ?? "—"}</dd>
                  </div>
                  <div>
                    <dt className="text-muted-foreground">Sobre</dt>
                    <dd>
                      {detail.entityType}
                      {detail.entityId ? ` #${detail.entityId}` : ""}
                    </dd>
                  </div>
                  <div>
                    <dt className="text-muted-foreground">Código del evento</dt>
                    <dd className="font-mono text-xs">{detail.event}</dd>
                  </div>
                </dl>
                <div className="grid gap-4 md:grid-cols-2">
                  <Snapshot title="Antes" value={detail.before} />
                  <Snapshot title="Después" value={detail.after} />
                </div>
              </div>
            )}
          </DialogContent>
        </Dialog>
      </PageContainer>
    </DashboardLayoutSection>
  );
}

function Snapshot({ title, value }: { title: string; value: unknown }) {
  return (
    <section aria-label={title}>
      <h3 className="mb-1 text-sm font-semibold">{title}</h3>
      {value === null || value === undefined ? (
        <p className="text-muted-foreground">Sin datos.</p>
      ) : (
        <pre className="max-h-72 overflow-auto rounded-md bg-muted p-3 text-xs">{JSON.stringify(value, null, 2)}</pre>
      )}
    </section>
  );
}
