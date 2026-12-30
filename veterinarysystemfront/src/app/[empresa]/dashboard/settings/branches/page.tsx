"use client";

import * as React from "react";
import { Loader2, Pencil, RotateCw } from "lucide-react";
import { toast } from "sonner";

import DashboardLayoutSection from "@/app/[empresa]/dashboard/dashboard-layout-section";
import { BranchService } from "@/app/[empresa]/dashboard/branche/services/branch-service";
import type { BranchResponse } from "@/app/[empresa]/dashboard/branche/types/branch-response";
import { FloatingLabelInput } from "@/components/floating-label-input";
import { FloatingLabelSelect } from "@/components/floating-label-select";
import { PageContainer } from "@/components/page/page-container";
import { PageHeader } from "@/components/page/page-header";
import { Button } from "@/components/ui/button";
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from "@/components/ui/dialog";
import { Skeleton } from "@/components/ui/skeleton";
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from "@/components/ui/table";
import { SETTINGS_URL } from "@/config/settings";
import { useUser } from "@/context/user-context";
import { getAaxiosErrorMessage, getFieldErrors } from "@/helpers/error";

const DEFAULT_ZONE = "America/Lima";

/** Zonas IANA que ofrece el navegador; si no las expone, al menos las de la región. */
function zoneOptions(): { value: string; label: string }[] {
  const intl = Intl as unknown as { supportedValuesOf?: (key: string) => string[] };
  const zones = intl.supportedValuesOf?.("timeZone") ?? [
    "America/Lima", "America/Bogota", "America/Guayaquil", "America/La_Paz", "America/Santiago",
    "America/Argentina/Buenos_Aires", "America/Mexico_City", "America/Caracas", "Europe/Madrid", "UTC",
  ];
  return zones.map((z) => ({ value: z, label: z.replace(/_/g, " ") }));
}

/** Hora actual en la zona, para que quien la elige vea el efecto («hoy» de agenda, caja y reportes). */
const nowIn = (zone: string) => {
  try {
    return new Intl.DateTimeFormat("es-PE", { dateStyle: "medium", timeStyle: "short", timeZone: zone }).format(new Date());
  } catch {
    return "—";
  }
};

/** Sucursales: nombre, dirección y zona horaria (ADR 0003 §5). La zona decide qué es «hoy» en esa sede. */
export default function BranchesSettingsPage() {
  const { userInfo, setUserInfo } = useUser();
  const [branches, setBranches] = React.useState<BranchResponse[]>([]);
  const [loading, setLoading] = React.useState(true);
  const [error, setError] = React.useState<string | null>(null);
  const [editing, setEditing] = React.useState<BranchResponse | null>(null);
  const [form, setForm] = React.useState({ name: "", location: "", timeZone: DEFAULT_ZONE });
  const [fieldErrors, setFieldErrors] = React.useState<Record<string, string>>({});
  const [saving, setSaving] = React.useState(false);
  const zones = React.useMemo(zoneOptions, []);

  const load = React.useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      setBranches(await BranchService.getBranches());
    } catch (e) {
      setError(getAaxiosErrorMessage(e) || "No pudimos cargar las sucursales.");
    } finally {
      setLoading(false);
    }
  }, []);

  React.useEffect(() => {
    void load();
  }, [load]);

  const open = (branch: BranchResponse) => {
    setEditing(branch);
    setForm({ name: branch.name, location: branch.location, timeZone: branch.timeZone || DEFAULT_ZONE });
    setFieldErrors({});
  };

  const save = async () => {
    if (!editing) return;
    setSaving(true);
    setFieldErrors({});
    try {
      const saved = await BranchService.updateBranch(editing.id, form);
      toast.success(`Sucursal «${saved.name}» guardada.`);
      setEditing(null);
      if (userInfo?.selectedBranch?.id === saved.id) setUserInfo({ ...userInfo, selectedBranch: saved });
      await load();
    } catch (e) {
      setFieldErrors(getFieldErrors(e));
      toast.error(getAaxiosErrorMessage(e) || "No pudimos guardar la sucursal.");
    } finally {
      setSaving(false);
    }
  };

  return (
    <DashboardLayoutSection>
      <PageContainer>
        <PageHeader
          backHref={SETTINGS_URL}
          backLabel="Configuración"
          title="Sucursales"
          description="La zona horaria de cada sede decide qué es «hoy» en su agenda, caja, vencimientos y reportes."
        />

        {error ? (
          <div className="flex flex-col items-start gap-3 rounded-lg border bg-card p-4">
            <p className="text-sm text-destructive" role="alert">{error}</p>
            <Button variant="outline" onClick={() => void load()}>
              <RotateCw className="mr-2 h-4 w-4" aria-hidden="true" /> Reintentar
            </Button>
          </div>
        ) : loading && branches.length === 0 ? (
          <Skeleton className="h-40 w-full" />
        ) : branches.length === 0 ? (
          <p className="text-sm text-muted-foreground">Aún no hay sucursales registradas.</p>
        ) : (
          <div className="overflow-x-auto rounded-lg border bg-card">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>Nombre</TableHead>
                  <TableHead>Dirección</TableHead>
                  <TableHead>Zona horaria</TableHead>
                  <TableHead>Hora local ahora</TableHead>
                  <TableHead className="w-12"><span className="sr-only">Acciones</span></TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {branches.map((b) => (
                  <TableRow key={b.id}>
                    <TableCell className="font-medium">{b.name}</TableCell>
                    <TableCell>{b.location}</TableCell>
                    <TableCell>{(b.timeZone || DEFAULT_ZONE).replace(/_/g, " ")}</TableCell>
                    <TableCell className="tabular-nums">{nowIn(b.timeZone || DEFAULT_ZONE)}</TableCell>
                    <TableCell>
                      <Button variant="ghost" size="icon" onClick={() => open(b)} aria-label={`Editar sucursal ${b.name}`}>
                        <Pencil className="h-4 w-4" aria-hidden="true" />
                      </Button>
                    </TableCell>
                  </TableRow>
                ))}
              </TableBody>
            </Table>
          </div>
        )}

        <Dialog open={!!editing} onOpenChange={(o) => !o && !saving && setEditing(null)}>
          <DialogContent className="sm:max-w-lg">
            <DialogHeader>
              <DialogTitle>Editar sucursal</DialogTitle>
              <DialogDescription>
                Al cambiar la zona horaria, «hoy» y «ahora» de esta sede se calculan con la nueva zona desde ese momento.
              </DialogDescription>
            </DialogHeader>
            <div className="space-y-4">
              <div>
                <FloatingLabelInput id="branch-name" label="Nombre" value={form.name} onChange={(name) => setForm((f) => ({ ...f, name }))} />
                {fieldErrors.name && <p className="mt-1 text-xs text-destructive">{fieldErrors.name}</p>}
              </div>
              <div>
                <FloatingLabelInput id="branch-location" label="Dirección" value={form.location} onChange={(location) => setForm((f) => ({ ...f, location }))} />
                {fieldErrors.location && <p className="mt-1 text-xs text-destructive">{fieldErrors.location}</p>}
              </div>
              <div>
                <FloatingLabelSelect
                  id="branch-zone"
                  label="Zona horaria"
                  value={form.timeZone}
                  options={zones}
                  onValueChange={(timeZone) => setForm((f) => ({ ...f, timeZone: timeZone || DEFAULT_ZONE }))}
                />
                <p className="mt-1 text-xs text-muted-foreground">Ahora en esa zona: {nowIn(form.timeZone)}</p>
                {fieldErrors.timeZone && <p className="mt-1 text-xs text-destructive">{fieldErrors.timeZone}</p>}
              </div>
            </div>
            <div className="flex justify-end gap-2 pt-2">
              <Button variant="outline" onClick={() => setEditing(null)} disabled={saving}>
                Cancelar
              </Button>
              <Button onClick={save} disabled={saving}>
                {saving && <Loader2 className="mr-2 h-4 w-4 animate-spin" aria-hidden="true" />}
                Guardar
              </Button>
            </div>
          </DialogContent>
        </Dialog>
      </PageContainer>
    </DashboardLayoutSection>
  );
}
