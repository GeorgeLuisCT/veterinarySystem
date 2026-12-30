'use client'

import { useCallback, useEffect, useState, type FormEvent } from 'react'
import { KeyRound, Loader2, Pencil, Plus, ShieldOff } from 'lucide-react'
import { useAuth } from '@/components/AuthContext'
import { ConfirmationDialog, Modal } from '@/components/ui/Modal'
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
  Select,
} from '@/components/ui/primitives'
import { getErrorMessage, platformApi } from '@/lib/api'
import { formatDateTime, ROLE_LABEL } from '@/lib/format'
import type { CreateTeamMemberInput, PlatformRole, TeamMember } from '@/lib/types'

const INITIAL_CREATE: CreateTeamMemberInput = {
  name: '',
  email: '',
  password: '',
  role: 'SUPPORT',
}

export default function TeamPage() {
  const { me, isOwner, loading: authLoading } = useAuth()

  const [members, setMembers] = useState<TeamMember[] | null>(null)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const [createOpen, setCreateOpen] = useState(false)
  const [createForm, setCreateForm] = useState<CreateTeamMemberInput>(INITIAL_CREATE)

  const [editTarget, setEditTarget] = useState<TeamMember | null>(null)
  const [editName, setEditName] = useState('')
  const [editRole, setEditRole] = useState<PlatformRole>('SUPPORT')
  const [editEnabled, setEditEnabled] = useState(true)

  const [passwordTarget, setPasswordTarget] = useState<TeamMember | null>(null)
  const [newPassword, setNewPassword] = useState('')

  const [reset2faTarget, setReset2faTarget] = useState<TeamMember | null>(null)

  const [busy, setBusy] = useState(false)
  const [modalError, setModalError] = useState('')

  const load = useCallback(async () => {
    if (!isOwner) return
    setLoading(true)
    setError('')
    try {
      setMembers(await platformApi.listTeam())
    } catch (err) {
      setError(getErrorMessage(err, 'No se pudo cargar el equipo de plataforma.'))
    } finally {
      setLoading(false)
    }
  }, [isOwner])

  useEffect(() => {
    if (!authLoading && isOwner) {
      void load()
    }
  }, [authLoading, isOwner, load])

  if (authLoading) {
    return (
      <PageContainer>
        <LoadingState label="Verificando permisos…" />
      </PageContainer>
    )
  }

  if (!isOwner) {
    return (
      <PageContainer>
        <PageHeader
          title="Equipo"
          description="Administración de cuentas del equipo de plataforma."
        />
        <Alert tone="warning">
          Esta sección es exclusiva para usuarios con rol <strong>Propietario (OWNER)</strong>.
        </Alert>
      </PageContainer>
    )
  }

  const handleCreate = async (e: FormEvent) => {
    e.preventDefault()
    setBusy(true)
    setModalError('')
    setNotice('')
    try {
      const created = await platformApi.createTeamMember({
        ...createForm,
        name: createForm.name.trim(),
        email: createForm.email.trim().toLowerCase(),
      })
      setCreateOpen(false)
      setCreateForm(INITIAL_CREATE)
      setNotice(`Miembro «${created.name}» creado correctamente.`)
      await load()
    } catch (err) {
      setModalError(getErrorMessage(err, 'No se pudo crear el miembro del equipo.'))
    } finally {
      setBusy(false)
    }
  }

  const openEdit = (m: TeamMember) => {
    setModalError('')
    setEditTarget(m)
    setEditName(m.name)
    setEditRole(m.role)
    setEditEnabled(m.isEnabled)
  }

  const handleEdit = async (e: FormEvent) => {
    e.preventDefault()
    if (!editTarget) return
    setBusy(true)
    setModalError('')
    setNotice('')
    try {
      await platformApi.updateTeamMember(editTarget.id, {
        name: editName.trim(),
        role: editRole,
        isEnabled: editEnabled,
      })
      setEditTarget(null)
      setNotice(`Miembro «${editName.trim()}» actualizado.`)
      await load()
    } catch (err) {
      setModalError(getErrorMessage(err, 'No se pudo actualizar el miembro.'))
    } finally {
      setBusy(false)
    }
  }

  const handleResetPassword = async (e: FormEvent) => {
    e.preventDefault()
    if (!passwordTarget) return
    setBusy(true)
    setModalError('')
    setNotice('')
    try {
      await platformApi.resetTeamPassword(passwordTarget.id, newPassword)
      setNotice(`Contraseña restablecida y sesiones cerradas para ${passwordTarget.email}.`)
      setPasswordTarget(null)
      setNewPassword('')
      await load()
    } catch (err) {
      setModalError(getErrorMessage(err, 'No se pudo restablecer la contraseña.'))
    } finally {
      setBusy(false)
    }
  }

  const handleReset2fa = async () => {
    if (!reset2faTarget) return
    setBusy(true)
    setModalError('')
    setNotice('')
    try {
      await platformApi.resetTeam2fa(reset2faTarget.id)
      setNotice(`2FA desactivado para ${reset2faTarget.email}.`)
      setReset2faTarget(null)
      await load()
    } catch (err) {
      setModalError(getErrorMessage(err, 'No se pudo quitar el 2FA.'))
    } finally {
      setBusy(false)
    }
  }

  return (
    <PageContainer>
      <PageHeader
        title="Equipo de plataforma"
        description="Controla quién tiene acceso al panel de superadministración y su nivel de permisos."
        actions={
          <Button
            onClick={() => {
              setModalError('')
              setCreateForm(INITIAL_CREATE)
              setCreateOpen(true)
            }}
          >
            <Plus className="h-4 w-4" />
            Nuevo miembro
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

      {loading && !members ? (
        <LoadingState label="Cargando miembros del equipo…" />
      ) : members && members.length === 0 ? (
        <EmptyState title="No hay miembros registrados" />
      ) : members ? (
        <div className="overflow-x-auto rounded-lg border border-border bg-card">
          <table className="w-full text-left text-sm">
            <thead className="border-b border-border bg-muted/50 text-xs uppercase text-muted-foreground">
              <tr>
                <th className="px-4 py-3">Miembro</th>
                <th className="px-4 py-3">Rol</th>
                <th className="px-4 py-3">Estado</th>
                <th className="px-4 py-3">2FA</th>
                <th className="px-4 py-3">Último acceso</th>
                <th className="px-4 py-3 text-right">Acciones</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-border">
              {members.map((m) => {
                const isSelf = me?.id === m.id
                return (
                  <tr key={m.id} className="hover:bg-muted/40">
                    <td className="px-4 py-3">
                      <p className="font-medium text-foreground">
                        {m.name}
                        {isSelf && (
                          <span className="ml-1.5 text-xs font-normal text-muted-foreground">
                            (tú)
                          </span>
                        )}
                      </p>
                      <p className="text-xs text-muted-foreground">{m.email}</p>
                    </td>
                    <td className="px-4 py-3">
                      <Badge tone={m.role === 'OWNER' ? 'info' : 'neutral'}>
                        {ROLE_LABEL[m.role] ?? m.role}
                      </Badge>
                    </td>
                    <td className="px-4 py-3">
                      <Badge tone={m.isEnabled ? 'success' : 'danger'}>
                        {m.isEnabled ? 'Habilitado' : 'Deshabilitado'}
                      </Badge>
                    </td>
                    <td className="px-4 py-3">
                      <Badge tone={m.totpEnabled ? 'success' : 'warning'}>
                        {m.totpEnabled ? 'Activo' : 'Inactivo'}
                      </Badge>
                    </td>
                    <td className="px-4 py-3 text-xs text-muted-foreground">
                      {formatDateTime(m.lastLoginAt)}
                    </td>
                    <td className="px-4 py-3">
                      <div className="flex items-center justify-end gap-1">
                        <Button
                          variant="ghost"
                          size="icon"
                          aria-label={`Editar ${m.name}`}
                          title="Editar miembro"
                          onClick={() => openEdit(m)}
                        >
                          <Pencil className="h-4 w-4" />
                        </Button>
                        <Button
                          variant="ghost"
                          size="icon"
                          aria-label={`Restablecer contraseña de ${m.name}`}
                          title="Restablecer contraseña"
                          onClick={() => {
                            setModalError('')
                            setNewPassword('')
                            setPasswordTarget(m)
                          }}
                        >
                          <KeyRound className="h-4 w-4" />
                        </Button>
                        {m.totpEnabled && (
                          <Button
                            variant="ghost"
                            size="icon"
                            aria-label={`Quitar 2FA de ${m.name}`}
                            title="Quitar 2FA"
                            onClick={() => {
                              setModalError('')
                              setReset2faTarget(m)
                            }}
                          >
                            <ShieldOff className="h-4 w-4 text-destructive" />
                          </Button>
                        )}
                      </div>
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      ) : null}

      {/* Modal: Nuevo miembro */}
      <Modal
        open={createOpen}
        title="Nuevo miembro del equipo"
        onClose={() => !busy && setCreateOpen(false)}
        maxWidth="max-w-md"
      >
        <form onSubmit={handleCreate} className="space-y-4">
          <Field label="Nombre completo" htmlFor="tm-name">
            <Input
              id="tm-name"
              required
              value={createForm.name}
              onChange={(e) => setCreateForm((f) => ({ ...f, name: e.target.value }))}
            />
          </Field>
          <Field label="Correo electrónico" htmlFor="tm-email">
            <Input
              id="tm-email"
              type="email"
              required
              value={createForm.email}
              onChange={(e) => setCreateForm((f) => ({ ...f, email: e.target.value }))}
            />
          </Field>
          <Field label="Contraseña inicial" htmlFor="tm-pass" hint="8 a 128 caracteres">
            <Input
              id="tm-pass"
              type="password"
              required
              minLength={8}
              maxLength={128}
              value={createForm.password}
              onChange={(e) => setCreateForm((f) => ({ ...f, password: e.target.value }))}
            />
          </Field>
          <Field label="Rol" htmlFor="tm-role">
            <Select
              id="tm-role"
              value={createForm.role}
              onChange={(e) =>
                setCreateForm((f) => ({ ...f, role: e.target.value as PlatformRole }))
              }
            >
              <option value="SUPPORT">Soporte (SUPPORT)</option>
              <option value="OWNER">Propietario (OWNER)</option>
            </Select>
          </Field>

          {modalError && <Alert tone="danger">{modalError}</Alert>}

          <div className="flex justify-end gap-2 pt-2">
            <Button variant="outline" disabled={busy} onClick={() => setCreateOpen(false)}>
              Cancelar
            </Button>
            <Button type="submit" disabled={busy}>
              {busy && <Loader2 className="h-4 w-4 animate-spin" />}
              Crear miembro
            </Button>
          </div>
        </form>
      </Modal>

      {/* Modal: Editar miembro */}
      <Modal
        open={editTarget !== null}
        title="Editar miembro"
        description={editTarget?.email}
        onClose={() => !busy && setEditTarget(null)}
        maxWidth="max-w-md"
      >
        {editTarget && (
          <form onSubmit={handleEdit} className="space-y-4">
            <Field label="Nombre" htmlFor="em-name">
              <Input
                id="em-name"
                required
                value={editName}
                onChange={(e) => setEditName(e.target.value)}
              />
            </Field>
            <Field label="Rol" htmlFor="em-role">
              <Select
                id="em-role"
                value={editRole}
                disabled={me?.id === editTarget.id}
                onChange={(e) => setEditRole(e.target.value as PlatformRole)}
              >
                <option value="SUPPORT">Soporte (SUPPORT)</option>
                <option value="OWNER">Propietario (OWNER)</option>
              </Select>
            </Field>
            <label className="flex cursor-pointer items-center gap-2 text-sm text-foreground">
              <input
                type="checkbox"
                checked={editEnabled}
                disabled={me?.id === editTarget.id}
                onChange={(e) => setEditEnabled(e.target.checked)}
              />
              Cuenta habilitada (al deshabilitar se cierran sus sesiones)
            </label>
            {me?.id === editTarget.id && (
              <p className="text-xs text-muted-foreground">
                No puedes cambiar tu propio rol ni deshabilitar tu propia cuenta.
              </p>
            )}
            {modalError && <Alert tone="danger">{modalError}</Alert>}
            <div className="flex justify-end gap-2 pt-2">
              <Button variant="outline" disabled={busy} onClick={() => setEditTarget(null)}>
                Cancelar
              </Button>
              <Button type="submit" disabled={busy}>
                {busy && <Loader2 className="h-4 w-4 animate-spin" />}
                Guardar
              </Button>
            </div>
          </form>
        )}
      </Modal>

      {/* Modal: Restablecer contraseña */}
      <Modal
        open={passwordTarget !== null}
        title="Restablecer contraseña"
        description={
          passwordTarget
            ? `Define una nueva contraseña para ${passwordTarget.email}. Se cerrarán todas sus sesiones activas.`
            : undefined
        }
        onClose={() => !busy && setPasswordTarget(null)}
        maxWidth="max-w-md"
      >
        <form onSubmit={handleResetPassword} className="space-y-4">
          <Field label="Nueva contraseña" htmlFor="rp-pass" hint="8 a 128 caracteres">
            <Input
              id="rp-pass"
              type="password"
              required
              minLength={8}
              maxLength={128}
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
            />
          </Field>
          {modalError && <Alert tone="danger">{modalError}</Alert>}
          <div className="flex justify-end gap-2 pt-2">
            <Button variant="outline" disabled={busy} onClick={() => setPasswordTarget(null)}>
              Cancelar
            </Button>
            <Button type="submit" variant="destructive" disabled={busy || newPassword.length < 8}>
              {busy && <Loader2 className="h-4 w-4 animate-spin" />}
              Restablecer contraseña
            </Button>
          </div>
        </form>
      </Modal>

      {/* Confirmación: Quitar 2FA */}
      <ConfirmationDialog
        open={reset2faTarget !== null}
        title="Quitar verificación en dos pasos"
        description={
          reset2faTarget
            ? `Se desactivará el 2FA de «${reset2faTarget.name}» (${reset2faTarget.email}). Podrá volver a configurarlo desde Mi cuenta.`
            : ''
        }
        confirmLabel="Quitar 2FA"
        variant="destructive"
        busy={busy}
        error={modalError}
        onClose={() => setReset2faTarget(null)}
        onConfirm={handleReset2fa}
      />
    </PageContainer>
  )
}
