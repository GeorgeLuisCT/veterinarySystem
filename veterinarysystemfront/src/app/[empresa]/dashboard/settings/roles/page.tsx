"use client";

import * as React from "react";
import { KeyRound, Loader2, Lock, PlusCircle, RotateCw, Trash2, Users } from "lucide-react";
import { toast } from "sonner";

import DashboardLayoutSection from "@/app/[empresa]/dashboard/dashboard-layout-section";
import { ConfirmationDialog } from "@/components/confirmation-dialog";
import { FloatingLabelInput } from "@/components/floating-label-input";
import { PageContainer } from "@/components/page/page-container";
import { PageHeader } from "@/components/page/page-header";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Checkbox } from "@/components/ui/checkbox";
import { Label } from "@/components/ui/label";
import { Skeleton } from "@/components/ui/skeleton";
import { Textarea } from "@/components/ui/textarea";
import { SETTINGS_URL } from "@/config/settings";
import { getAaxiosErrorMessage, getFieldErrors } from "@/helpers/error";
import { cn } from "@/lib/utils";
import RolesService, { type PermissionGroup, type RoleResponse } from "@/services/roles-service";

type Draft = { id: string | null; name: string; description: string; permissions: Set<string> };

const toDraft = (role: RoleResponse | null): Draft => ({
  id: role?.id ?? null,
  name: role?.name ?? "",
  description: role?.description ?? "",
  permissions: new Set(role?.permissions ?? []),
});

/**
 * Roles y permisos de la clínica (ADR 0003 §6). Cada rol es un conjunto de permisos `modulo.accion`;
 * los de fábrica se pueden ajustar, los propios además eliminar. El administrador tiene todo y no se edita.
 */
export default function RolesSettingsPage() {
  const [roles, setRoles] = React.useState<RoleResponse[]>([]);
  const [groups, setGroups] = React.useState<PermissionGroup[]>([]);
  const [loading, setLoading] = React.useState(true);
  const [loadError, setLoadError] = React.useState<string | null>(null);
  const [selectedId, setSelectedId] = React.useState<string | "new" | null>(null);
  const [draft, setDraft] = React.useState<Draft>(toDraft(null));
  const [errors, setErrors] = React.useState<Record<string, string>>({});
  const [saving, setSaving] = React.useState(false);
  const [confirmDelete, setConfirmDelete] = React.useState(false);

  const selected = selectedId && selectedId !== "new" ? roles.find((r) => r.id === selectedId) ?? null : null;
  const locked = selected?.locked ?? false;

  const load = React.useCallback(async (keep?: string) => {
    setLoading(true);
    setLoadError(null);
    try {
      const [list, catalog] = await Promise.all([RolesService.list(), RolesService.permissions()]);
      setRoles(list);
      setGroups(catalog);
      const next = list.find((r) => r.id === keep) ?? list[0] ?? null;
      setSelectedId(next?.id ?? null);
      setDraft(toDraft(next));
    } catch (error) {
      setLoadError(getAaxiosErrorMessage(error) || "No pudimos cargar los roles.");
    } finally {
      setLoading(false);
    }
  }, []);

  React.useEffect(() => {
    void load();
  }, [load]);

  const pick = (role: RoleResponse) => {
    setSelectedId(role.id);
    setDraft(toDraft(role));
    setErrors({});
  };

  const startNew = () => {
    setSelectedId("new");
    setDraft(toDraft(null));
    setErrors({});
  };

  const toggle = (code: string, on: boolean) =>
    setDraft((d) => {
      const permissions = new Set(d.permissions);
      if (on) permissions.add(code);
      else permissions.delete(code);
      return { ...d, permissions };
    });

  const toggleGroup = (group: PermissionGroup, on: boolean) =>
    setDraft((d) => {
      const permissions = new Set(d.permissions);
      group.permissions.forEach((p) => (on ? permissions.add(p.code) : permissions.delete(p.code)));
      return { ...d, permissions };
    });

  const save = async () => {
    setSaving(true);
    setErrors({});
    const body = { name: draft.name.trim(), description: draft.description.trim() || null, permissions: [...draft.permissions] };
    try {
      const saved = draft.id === null ? await RolesService.create(body) : await RolesService.update(draft.id, body);
      toast.success(
        draft.id === null
          ? `Rol «${saved.name}» creado.`
          : "Rol guardado. Los cambios se aplican cuando cada usuario renueva su sesión (máximo 15 minutos)."
      );
      await load(saved.id);
    } catch (error) {
      setErrors(getFieldErrors(error));
      toast.error(getAaxiosErrorMessage(error) || "No pudimos guardar el rol.");
    } finally {
      setSaving(false);
    }
  };

  const remove = async () => {
    if (!selected) return;
    setConfirmDelete(false);
    try {
      await RolesService.remove(selected.id);
      toast.success(`Rol «${selected.name}» eliminado.`);
      await load();
    } catch (error) {
      toast.error(getAaxiosErrorMessage(error) || "No pudimos eliminar el rol.");
    }
  };

  return (
    <DashboardLayoutSection>
      <PageContainer>
        <PageHeader
          backHref={SETTINGS_URL}
          backLabel="Configuración"
          title="Roles y permisos"
          description="Qué puede hacer cada rol. Un usuario puede tener varios roles y suma sus permisos."
          actions={
            <Button onClick={startNew} disabled={loading}>
              <PlusCircle className="mr-2 h-4 w-4" aria-hidden="true" /> Nuevo rol
            </Button>
          }
        />

        {loadError ? (
          <Card>
            <CardContent className="flex flex-col items-start gap-3 py-6">
              <p className="text-sm text-destructive" role="alert">{loadError}</p>
              <Button variant="outline" onClick={() => void load()}>
                <RotateCw className="mr-2 h-4 w-4" aria-hidden="true" /> Reintentar
              </Button>
            </CardContent>
          </Card>
        ) : loading && roles.length === 0 ? (
          <div className="grid gap-4 lg:grid-cols-[18rem_1fr]">
            <Skeleton className="h-80 w-full" />
            <Skeleton className="h-80 w-full" />
          </div>
        ) : (
          <div className="grid gap-4 lg:grid-cols-[18rem_1fr]">
            <nav aria-label="Roles" className="rounded-lg border bg-card p-2">
              <ul className="space-y-1">
                {roles.map((role) => (
                  <li key={role.id}>
                    <button
                      type="button"
                      onClick={() => pick(role)}
                      aria-current={selectedId === role.id ? "true" : undefined}
                      className={cn(
                        "flex w-full items-center justify-between gap-2 rounded-md px-3 py-2 text-left text-sm transition-colors",
                        "focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring",
                        selectedId === role.id ? "bg-muted font-medium" : "hover:bg-muted/60"
                      )}
                    >
                      <span className="flex min-w-0 items-center gap-2">
                        {role.locked ? (
                          <Lock className="h-4 w-4 shrink-0 text-muted-foreground" aria-hidden="true" />
                        ) : (
                          <KeyRound className="h-4 w-4 shrink-0 text-muted-foreground" aria-hidden="true" />
                        )}
                        <span className="truncate">{role.name}</span>
                      </span>
                      <span className="flex shrink-0 items-center gap-1 text-xs text-muted-foreground" title="Usuarios con este rol">
                        <Users className="h-3.5 w-3.5" aria-hidden="true" />
                        <span className="sr-only">Usuarios:</span>
                        {role.users}
                      </span>
                    </button>
                  </li>
                ))}
                {selectedId === "new" && (
                  <li className="rounded-md bg-muted px-3 py-2 text-sm font-medium">Nuevo rol</li>
                )}
              </ul>
            </nav>

            {selectedId === null ? (
              <Card>
                <CardContent className="py-6 text-sm text-muted-foreground">
                  Elige un rol de la lista o crea uno nuevo.
                </CardContent>
              </Card>
            ) : (
              <Card>
                <CardHeader className="gap-1">
                  <div className="flex flex-wrap items-center gap-2">
                    <CardTitle>{selectedId === "new" ? "Nuevo rol" : selected?.name}</CardTitle>
                    {selected?.locked && <Badge variant="outline">Acceso total</Badge>}
                    {selected && !selected.locked && (
                      <Badge variant="secondary">{selected.isSystem ? "De fábrica" : "Propio"}</Badge>
                    )}
                  </div>
                  <CardDescription>
                    {locked
                      ? "El administrador tiene siempre todos los permisos y no se puede editar: así nunca te quedas sin acceso."
                      : `${draft.permissions.size} permisos marcados. Se aplican a los usuarios del rol al renovar su sesión.`}
                  </CardDescription>
                </CardHeader>
                <CardContent className="space-y-6">
                  <div className="grid gap-4 md:grid-cols-2">
                    <div>
                      <FloatingLabelInput
                        id="role-name"
                        label="Nombre del rol"
                        value={draft.name}
                        disabled={locked}
                        onChange={(name) => setDraft((d) => ({ ...d, name }))}
                      />
                      {errors.name && <p className="mt-1 text-xs text-destructive">{errors.name}</p>}
                    </div>
                    <div className="space-y-1">
                      <Label htmlFor="role-description" className="text-xs text-muted-foreground">
                        Descripción (opcional)
                      </Label>
                      <Textarea
                        id="role-description"
                        rows={2}
                        value={draft.description}
                        disabled={locked}
                        onChange={(e) => setDraft((d) => ({ ...d, description: e.target.value }))}
                      />
                      {errors.description && <p className="text-xs text-destructive">{errors.description}</p>}
                    </div>
                  </div>

                  {errors.permissions && (
                    <p className="text-sm text-destructive" role="alert">{errors.permissions}</p>
                  )}

                  <div className="grid gap-4 md:grid-cols-2">
                    {groups.map((group) => {
                      const marked = group.permissions.filter((p) => draft.permissions.has(p.code)).length;
                      const all = marked === group.permissions.length;
                      const groupId = `group-${group.group.replace(/\W+/g, "-")}`;
                      return (
                        <fieldset key={group.group} className="rounded-lg border p-3" aria-labelledby={groupId}>
                          <div className="mb-2 flex items-center justify-between gap-2">
                            <legend id={groupId} className="text-sm font-semibold">
                              {group.group}
                            </legend>
                            {!locked && (
                              <Button
                                type="button"
                                variant="ghost"
                                size="sm"
                                onClick={() => toggleGroup(group, !all)}
                                aria-label={`${all ? "Quitar" : "Marcar"} todos los permisos de ${group.group}`}
                              >
                                {all ? "Quitar todos" : "Marcar todos"}
                              </Button>
                            )}
                          </div>
                          <ul className="space-y-2">
                            {group.permissions.map((p) => {
                              const id = `perm-${p.code}`;
                              return (
                                <li key={p.code} className="flex items-start gap-2">
                                  <Checkbox
                                    id={id}
                                    checked={locked || draft.permissions.has(p.code)}
                                    disabled={locked}
                                    onCheckedChange={(v) => toggle(p.code, v === true)}
                                    className="mt-0.5"
                                  />
                                  <Label htmlFor={id} className="text-sm font-normal leading-snug">
                                    {p.label}
                                    <span className="block text-xs text-muted-foreground">{p.code}</span>
                                  </Label>
                                </li>
                              );
                            })}
                          </ul>
                        </fieldset>
                      );
                    })}
                  </div>

                  {!locked && (
                    <div className="flex flex-wrap justify-end gap-2 border-t pt-4">
                      {selected && !selected.isSystem && (
                        <Button
                          variant="outline"
                          onClick={() => setConfirmDelete(true)}
                          disabled={saving || selected.users > 0}
                          title={selected.users > 0 ? "Quita el rol a sus usuarios antes de eliminarlo" : undefined}
                        >
                          <Trash2 className="mr-2 h-4 w-4" aria-hidden="true" /> Eliminar rol
                        </Button>
                      )}
                      <Button onClick={save} disabled={saving}>
                        {saving && <Loader2 className="mr-2 h-4 w-4 animate-spin" aria-hidden="true" />}
                        {selectedId === "new" ? "Crear rol" : "Guardar cambios"}
                      </Button>
                    </div>
                  )}
                </CardContent>
              </Card>
            )}
          </div>
        )}

        <ConfirmationDialog
          open={confirmDelete}
          onClose={() => setConfirmDelete(false)}
          title="Eliminar rol"
          description={`Se eliminará el rol «${selected?.name ?? ""}». Ningún usuario lo tiene asignado. Esta acción queda en el registro de actividad.`}
          onConfirm={() => void remove()}
          confirmText="Eliminar"
          confirmVariant="destructive"
          showTooltip={false}
        />
      </PageContainer>
    </DashboardLayoutSection>
  );
}
