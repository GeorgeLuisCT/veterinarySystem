'use client'

import { Suspense, useState, type FormEvent } from 'react'
import Link from 'next/link'
import { useSearchParams } from 'next/navigation'
import { Loader2 } from 'lucide-react'
import { AuthScreen } from '@/components/AuthScreen'
import { Alert, Button, Field, Input } from '@/components/ui/primitives'
import { ApiError, getErrorMessage, sessionApi } from '@/lib/api'

const MIN = 8
const MAX = 128

function ResetPasswordForm() {
  const token = useSearchParams().get('token') ?? ''
  const [password, setPassword] = useState('')
  const [confirm, setConfirm] = useState('')
  const [busy, setBusy] = useState(false)
  const [done, setDone] = useState('')
  const [error, setError] = useState('')

  const lengthError =
    password.length > 0 && (password.length < MIN || password.length > MAX)
      ? `La contraseña debe tener entre ${MIN} y ${MAX} caracteres`
      : ''
  const mismatch = confirm.length > 0 && confirm !== password ? 'Las contraseñas no coinciden' : ''

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    if (lengthError || mismatch) return
    setError('')
    setBusy(true)
    try {
      const res = await sessionApi.resetPassword(token, password)
      setDone(res.message)
    } catch (err) {
      setError((err instanceof ApiError && err.fieldError('newPassword')) || getErrorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  if (!token) {
    return (
      <AuthScreen title="Enlace incompleto" description="Abre el enlace completo que te llegó por correo.">
        <Link href="/forgot-password" className="text-sm font-medium text-primary hover:underline">
          Pedir un enlace nuevo
        </Link>
      </AuthScreen>
    )
  }

  if (done) {
    return (
      <AuthScreen title="Contraseña actualizada" description="Cerramos las sesiones que tenías abiertas.">
        <Alert tone="success">{done}</Alert>
        <Link href="/login" className="text-sm font-medium text-primary hover:underline">
          Iniciar sesión (con tu código de verificación)
        </Link>
      </AuthScreen>
    )
  }

  return (
    <AuthScreen title="Crea tu nueva contraseña" description={`Usa entre ${MIN} y ${MAX} caracteres.`}>
      <form onSubmit={submit} className="space-y-4">
        <Field label="Contraseña nueva" htmlFor="password">
          <Input
            id="password"
            type="password"
            required
            autoFocus
            autoComplete="new-password"
            aria-invalid={Boolean(lengthError)}
            value={password}
            onChange={(e) => setPassword(e.target.value)}
          />
        </Field>
        {lengthError && <p className="text-xs text-danger-strong">{lengthError}</p>}
        <Field label="Repite la contraseña" htmlFor="confirm">
          <Input
            id="confirm"
            type="password"
            required
            autoComplete="new-password"
            aria-invalid={Boolean(mismatch)}
            value={confirm}
            onChange={(e) => setConfirm(e.target.value)}
          />
        </Field>
        {mismatch && <p className="text-xs text-danger-strong">{mismatch}</p>}
        {error && (
          <Alert
            tone="danger"
            action={
              <Link href="/forgot-password" className="text-xs font-medium underline">
                Pedir otro enlace
              </Link>
            }
          >
            {error}
          </Alert>
        )}
        <Button
          type="submit"
          className="w-full"
          disabled={busy || !password || !confirm || Boolean(lengthError) || Boolean(mismatch)}
        >
          {busy && <Loader2 className="h-4 w-4 animate-spin" />}
          {busy ? 'Guardando…' : 'Guardar contraseña'}
        </Button>
      </form>
    </AuthScreen>
  )
}

export default function ResetPasswordPage() {
  return (
    <Suspense fallback={<div className="min-h-svh bg-background" />}>
      <ResetPasswordForm />
    </Suspense>
  )
}
