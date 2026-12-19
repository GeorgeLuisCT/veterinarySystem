'use client'

import { useState, type FormEvent } from 'react'
import { Loader2, ShieldCheck } from 'lucide-react'
import { useAuth } from '@/components/AuthContext'
import {
  Alert,
  Badge,
  Button,
  Card,
  Field,
  Input,
  LoadingState,
  PageContainer,
  PageHeader,
} from '@/components/ui/primitives'
import { ApiError, getErrorMessage, sessionApi } from '@/lib/api'
import { formatDateTime, ROLE_LABEL } from '@/lib/format'

export default function AccountPage() {
  const { me, loading, refresh } = useAuth()

  const [currentPassword, setCurrentPassword] = useState('')
  const [newPassword, setNewPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const lengthError =
    newPassword.length > 0 && (newPassword.length < 8 || newPassword.length > 128)
      ? 'La contraseña debe tener entre 8 y 128 caracteres'
      : ''
  const mismatch =
    confirmPassword.length > 0 && confirmPassword !== newPassword ? 'Las contraseñas no coinciden' : ''

  const handleChangePassword = async (e: FormEvent) => {
    e.preventDefault()
    if (lengthError || mismatch) return
    setBusy(true)
    setError('')
    setNotice('')
    try {
      const res = await sessionApi.changePassword(currentPassword, newPassword)
      setCurrentPassword('')
      setNewPassword('')
      setConfirmPassword('')
      await refresh()
      setNotice(res.message)
    } catch (err) {
      setError(
        (err instanceof ApiError && (err.fieldError('currentPassword') || err.fieldError('newPassword'))) ||
          getErrorMessage(err, 'No se pudo cambiar la contraseña.')
      )
    } finally {
      setBusy(false)
    }
  }

  if (loading && !me) {
    return (
      <PageContainer>
        <LoadingState label="Cargando perfil…" />
      </PageContainer>
    )
  }

  if (!me) return null

  return (
    <PageContainer className="max-w-3xl">
      <PageHeader
        title="Mi cuenta"
        description="Información de tu perfil en el equipo de plataforma y seguridad de acceso."
      />

      {notice && <Alert tone="success">{notice}</Alert>}
      {error && <Alert tone="danger">{error}</Alert>}

      <Card>
        <h2 className="text-base font-semibold text-foreground">Datos del operador</h2>
        <dl className="mt-4 grid grid-cols-1 gap-4 text-sm sm:grid-cols-2">
          <div>
            <dt className="text-xs text-muted-foreground">Nombre</dt>
            <dd className="mt-0.5 font-medium text-foreground">{me.name}</dd>
          </div>
          <div>
            <dt className="text-xs text-muted-foreground">Correo</dt>
            <dd className="mt-0.5 font-medium text-foreground">{me.email}</dd>
          </div>
          <div>
            <dt className="text-xs text-muted-foreground">Rol</dt>
            <dd className="mt-1">
              <Badge tone={me.role === 'OWNER' ? 'info' : 'neutral'}>{ROLE_LABEL[me.role] ?? me.role}</Badge>
            </dd>
          </div>
          <div>
            <dt className="text-xs text-muted-foreground">Último acceso</dt>
            <dd className="mt-0.5 text-foreground">{formatDateTime(me.lastLoginAt)}</dd>
          </div>
        </dl>
      </Card>

      {/* 2FA obligatorio: se configura en el primer inicio de sesión. Si se pierde el teléfono, un OWNER lo reinicia
          desde «Equipo» y el siguiente inicio de sesión vuelve a pedir la configuración. */}
      <Card className="space-y-2">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div className="flex items-center gap-2">
            <ShieldCheck className="h-5 w-5 text-success" aria-hidden="true" />
            <h2 className="text-base font-semibold text-foreground">Verificación en dos pasos (2FA · TOTP)</h2>
          </div>
          <Badge tone={me.totpEnabled ? 'success' : 'warning'}>{me.totpEnabled ? 'Activo' : 'Pendiente'}</Badge>
        </div>
        <p className="text-sm text-muted-foreground">
          Es obligatoria para todo el equipo de plataforma y no se puede desactivar. Si pierdes acceso a tu aplicación
          autenticadora, pide a un responsable (OWNER) que la reinicie desde «Equipo»: al volver a ingresar la
          configurarás de nuevo.
        </p>
      </Card>

      <Card>
        <h2 className="text-base font-semibold text-foreground">Cambiar contraseña</h2>
        <p className="mt-1 text-sm text-muted-foreground">
          Se mantiene esta sesión y se cierran las demás que tengas abiertas.
        </p>
        <form onSubmit={handleChangePassword} className="mt-4 max-w-sm space-y-4">
          <Field label="Contraseña actual" htmlFor="current-password">
            <Input
              id="current-password"
              type="password"
              required
              autoComplete="current-password"
              value={currentPassword}
              onChange={(e) => setCurrentPassword(e.target.value)}
            />
          </Field>
          <Field label="Contraseña nueva" htmlFor="new-password" hint="8 a 128 caracteres">
            <Input
              id="new-password"
              type="password"
              required
              autoComplete="new-password"
              aria-invalid={Boolean(lengthError)}
              value={newPassword}
              onChange={(e) => setNewPassword(e.target.value)}
            />
          </Field>
          {lengthError && <p className="text-xs text-danger-strong">{lengthError}</p>}
          <Field label="Repite la contraseña nueva" htmlFor="confirm-password">
            <Input
              id="confirm-password"
              type="password"
              required
              autoComplete="new-password"
              aria-invalid={Boolean(mismatch)}
              value={confirmPassword}
              onChange={(e) => setConfirmPassword(e.target.value)}
            />
          </Field>
          {mismatch && <p className="text-xs text-danger-strong">{mismatch}</p>}
          <Button
            type="submit"
            disabled={
              busy || !currentPassword || !newPassword || !confirmPassword || Boolean(lengthError) || Boolean(mismatch)
            }
          >
            {busy && <Loader2 className="h-4 w-4 animate-spin" />}
            Cambiar contraseña
          </Button>
        </form>
      </Card>
    </PageContainer>
  )
}
