'use client'

import { useState, type FormEvent } from 'react'
import Link from 'next/link'
import { ArrowLeft, Loader2 } from 'lucide-react'
import { AuthScreen } from '@/components/AuthScreen'
import { Alert, Button, Field, Input } from '@/components/ui/primitives'
import { getErrorMessage, sessionApi } from '@/lib/api'

/** Pide el enlace de recuperación. La respuesta es la misma exista o no la cuenta. */
export default function ForgotPasswordPage() {
  const [email, setEmail] = useState('')
  const [busy, setBusy] = useState(false)
  const [sent, setSent] = useState('')
  const [error, setError] = useState('')

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setError('')
    setBusy(true)
    try {
      const res = await sessionApi.forgotPassword(email.trim())
      setSent(res.message)
    } catch (err) {
      setError(getErrorMessage(err))
    } finally {
      setBusy(false)
    }
  }

  return (
    <AuthScreen
      title="Recuperar contraseña"
      description="Escribe el correo de tu cuenta del equipo de plataforma y te enviaremos un enlace."
    >
      {sent ? (
        <Alert tone="success">{sent}</Alert>
      ) : (
        <form onSubmit={submit} className="space-y-4">
          <Field label="Correo electrónico" htmlFor="email">
            <Input
              id="email"
              type="email"
              required
              autoFocus
              autoComplete="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
            />
          </Field>
          {error && <Alert tone="danger">{error}</Alert>}
          <Button type="submit" className="w-full" disabled={busy || !email.trim()}>
            {busy && <Loader2 className="h-4 w-4 animate-spin" />}
            {busy ? 'Enviando…' : 'Enviar enlace'}
          </Button>
        </form>
      )}
      <p className="text-xs text-muted-foreground">
        El enlace vence en 60 minutos. Cambiar la contraseña no desactiva la verificación en dos pasos.
      </p>
      <Link href="/login" className="inline-flex items-center gap-1 text-sm text-muted-foreground hover:text-foreground">
        <ArrowLeft className="h-4 w-4" aria-hidden="true" /> Volver a iniciar sesión
      </Link>
    </AuthScreen>
  )
}
