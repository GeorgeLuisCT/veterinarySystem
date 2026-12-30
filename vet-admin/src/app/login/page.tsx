'use client'

import { Suspense, useEffect, useState, type FormEvent } from 'react'
import Link from 'next/link'
import QRCode from 'qrcode'
import { useSearchParams } from 'next/navigation'
import { ArrowLeft, Eye, EyeOff, Loader2, PawPrint, ShieldCheck } from 'lucide-react'
import { ApiError, getErrorMessage, sessionApi } from '@/lib/api'
import type { TwoFactorSetup } from '@/lib/types'
import ThemeToggle from '@/components/ui/ThemeToggle'
import { Alert, Button, Field, Input } from '@/components/ui/primitives'

function safeNextPath(raw: string | null): string {
  if (!raw || !raw.startsWith('/') || raw.startsWith('//')) return '/'
  return raw
}

function LoginFormInner() {
  const searchParams = useSearchParams()
  const nextPath = safeNextPath(searchParams.get('next'))
  const reason = searchParams.get('reason')

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [showPassword, setShowPassword] = useState(false)
  const [needs2fa, setNeeds2fa] = useState(false)
  // 2FA obligatorio sin configurar: se muestra el QR y se pide el primer código antes de abrir la sesión.
  const [setup, setSetup] = useState<TwoFactorSetup | null>(null)
  const [qrDataUrl, setQrDataUrl] = useState('')
  const [code, setCode] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')

  useEffect(() => {
    if (!setup) {
      setQrDataUrl('')
      return
    }
    QRCode.toDataURL(setup.otpAuthUri, { width: 200, margin: 1 })
      .then(setQrDataUrl)
      .catch(() => setQrDataUrl(''))
  }, [setup])

  const handleActivate = async (e: FormEvent) => {
    e.preventDefault()
    setError('')
    setBusy(true)
    try {
      await sessionApi.activate2fa(code.trim())
      window.location.replace(nextPath)
    } catch (err) {
      setError(getErrorMessage(err, 'Código inválido. Revisa la hora de tu teléfono e intenta de nuevo.'))
      setBusy(false)
    }
  }

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault()
    setError('')
    setBusy(true)

    try {
      const result = await sessionApi.login(email.trim(), password, needs2fa ? code.trim() : undefined)
      if (result.twoFactorSetupRequired) {
        setSetup(await sessionApi.setup2fa())
        setCode('')
        setBusy(false)
        return
      }
      window.location.replace(nextPath)
    } catch (err) {
      if (err instanceof ApiError && err.code === 'TWO_FACTOR_REQUIRED') {
        setNeeds2fa(true)
        setCode('')
        setError('')
      } else {
        setError(getErrorMessage(err, 'No se pudo iniciar sesión.'))
      }
      setBusy(false)
    }
  }

  return (
    <div className="grid min-h-svh lg:grid-cols-[minmax(0,5fr)_minmax(0,6fr)]">
      {/* Panel lateral de marca (escritorio) */}
      <aside className="hidden flex-col justify-between border-r border-border bg-sidebar p-10 lg:flex">
        <div className="flex items-center gap-3">
          <span className="flex h-10 w-10 items-center justify-center rounded-lg bg-primary/15 text-primary">
            <PawPrint className="h-5 w-5" aria-hidden="true" />
          </span>
          <div>
            <span className="block text-base font-semibold text-foreground">
              Gaedet Vet · Administración
            </span>
            <span className="block text-xs text-muted-foreground">
              Consola interna de plataforma
            </span>
          </div>
        </div>

        <div className="max-w-md space-y-3">
          <h2 className="text-2xl font-semibold tracking-tight text-foreground">
            Control centralizado de clínicas, planes y soporte
          </h2>
          <p className="text-sm text-muted-foreground">
            Gestiona cuentas activas, períodos de prueba, catálogo modular en soles, cobros,
            auditoría y acceso de soporte en un entorno aislado.
          </p>
        </div>

        <p className="text-xs text-muted-foreground">
          © {new Date().getFullYear()} Gaedet Vet · Uso exclusivo del equipo de plataforma
        </p>
      </aside>

      {/* Formulario */}
      <main className="relative flex items-center justify-center px-4 py-10 sm:px-8">
        <div className="absolute top-4 right-4">
          <ThemeToggle />
        </div>

        <div className="w-full max-w-sm space-y-6">
          <div className="flex items-center gap-2.5 lg:hidden">
            <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-primary/15 text-primary">
              <PawPrint className="h-4 w-4" aria-hidden="true" />
            </span>
            <div>
              <span className="block text-sm font-semibold">Gaedet Vet · Administración</span>
              <span className="block text-xs text-muted-foreground">Consola de plataforma</span>
            </div>
          </div>

          {reason === 'session_revoked' && !error && (
            <Alert tone="warning">
              Tu sesión fue cerrada o tu cuenta fue actualizada. Inicia sesión nuevamente.
            </Alert>
          )}
          {reason === 'expired' && !error && (
            <Alert tone="info">Tu sesión venció. Ingresa tus credenciales para continuar.</Alert>
          )}

          {setup ? (
            <>
              <div className="space-y-1">
                <div className="flex items-center gap-2">
                  <ShieldCheck className="h-5 w-5 text-primary" aria-hidden="true" />
                  <h1 className="text-2xl font-semibold tracking-tight">Configura la verificación en dos pasos</h1>
                </div>
                <p className="text-sm text-muted-foreground">
                  Es obligatoria para el equipo de plataforma. Escanea el código con Google Authenticator, Authy o
                  1Password e ingresa el código de 6 dígitos que muestra.
                </p>
              </div>
              <form onSubmit={handleActivate} className="space-y-4">
                {qrDataUrl && (
                  // eslint-disable-next-line @next/next/no-img-element
                  <img
                    src={qrDataUrl}
                    alt="Código QR para configurar la verificación en dos pasos"
                    width={180}
                    height={180}
                    className="rounded-md border border-border bg-card p-1"
                  />
                )}
                <div className="space-y-1 text-xs">
                  <p className="text-muted-foreground">¿No puedes escanear? Ingresa esta clave en tu aplicación:</p>
                  <code className="block break-all rounded border border-border bg-muted px-2 py-1 font-mono text-foreground">
                    {setup.secret}
                  </code>
                </div>
                <Field label="Código de 6 dígitos" htmlFor="activate-code">
                  <Input
                    id="activate-code"
                    inputMode="numeric"
                    pattern="[0-9]{6}"
                    maxLength={6}
                    required
                    autoFocus
                    autoComplete="one-time-code"
                    placeholder="000000"
                    className="font-mono text-center text-lg tracking-widest"
                    value={code}
                    onChange={(e) => setCode(e.target.value.replace(/\D/g, '').slice(0, 6))}
                  />
                </Field>
                {error && <Alert tone="danger">{error}</Alert>}
                <Button type="submit" className="w-full" disabled={busy || code.length !== 6}>
                  {busy && <Loader2 className="h-4 w-4 animate-spin" />}
                  {busy ? 'Activando…' : 'Activar e ingresar'}
                </Button>
              </form>
            </>
          ) : !needs2fa ? (
            <>
              <div className="space-y-1">
                <h1 className="text-2xl font-semibold tracking-tight">Iniciar sesión</h1>
                <p className="text-sm text-muted-foreground">
                  Accede con tu cuenta del equipo de plataforma.
                </p>
              </div>

              <form onSubmit={handleSubmit} className="space-y-4">
                <Field label="Correo electrónico" htmlFor="email">
                  <Input
                    id="email"
                    type="email"
                    required
                    autoComplete="email"
                    autoFocus
                    placeholder="super@vet.local"
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                  />
                </Field>

                <Field label="Contraseña" htmlFor="password">
                  <div className="relative">
                    <Input
                      id="password"
                      type={showPassword ? 'text' : 'password'}
                      required
                      autoComplete="current-password"
                      className="pr-10"
                      value={password}
                      onChange={(e) => setPassword(e.target.value)}
                    />
                    <button
                      type="button"
                      onClick={() => setShowPassword((v) => !v)}
                      aria-label={showPassword ? 'Ocultar contraseña' : 'Mostrar contraseña'}
                      className="absolute inset-y-0 right-0 flex w-10 cursor-pointer items-center justify-center text-muted-foreground hover:text-foreground"
                    >
                      {showPassword ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                    </button>
                  </div>
                </Field>

                <div className="flex -mt-2 justify-end">
                  <Link
                    href="/forgot-password"
                    className="text-xs text-muted-foreground underline-offset-4 hover:text-foreground hover:underline"
                  >
                    ¿Olvidaste tu contraseña?
                  </Link>
                </div>

                {error && <Alert tone="danger">{error}</Alert>}

                <Button
                  type="submit"
                  className="w-full"
                  disabled={busy || !email.trim() || !password}
                >
                  {busy && <Loader2 className="h-4 w-4 animate-spin" />}
                  {busy ? 'Verificando…' : 'Ingresar'}
                </Button>
              </form>
            </>
          ) : (
            <>
              <div className="space-y-1">
                <button
                  type="button"
                  onClick={() => {
                    setNeeds2fa(false)
                    setCode('')
                    setError('')
                  }}
                  className="mb-2 inline-flex cursor-pointer items-center gap-1 text-xs font-medium text-muted-foreground hover:text-foreground"
                >
                  <ArrowLeft className="h-3.5 w-3.5" />
                  Cambiar cuenta
                </button>
                <div className="flex items-center gap-2">
                  <ShieldCheck className="h-5 w-5 text-primary" aria-hidden="true" />
                  <h1 className="text-2xl font-semibold tracking-tight">
                    Verificación en dos pasos
                  </h1>
                </div>
                <p className="text-sm text-muted-foreground">
                  Ingresa el código de 6 dígitos de tu aplicación autenticadora para{' '}
                  <span className="font-medium text-foreground">{email.trim()}</span>.
                </p>
              </div>

              <form onSubmit={handleSubmit} className="space-y-4">
                <Field label="Código de 6 dígitos" htmlFor="totp-code">
                  <Input
                    id="totp-code"
                    inputMode="numeric"
                    pattern="[0-9]{6}"
                    maxLength={6}
                    required
                    autoFocus
                    autoComplete="one-time-code"
                    placeholder="000000"
                    className="font-mono text-center text-lg tracking-widest"
                    value={code}
                    onChange={(e) => setCode(e.target.value.replace(/\D/g, '').slice(0, 6))}
                  />
                </Field>

                {error && <Alert tone="danger">{error}</Alert>}

                <Button type="submit" className="w-full" disabled={busy || code.length !== 6}>
                  {busy && <Loader2 className="h-4 w-4 animate-spin" />}
                  {busy ? 'Validando código…' : 'Verificar e ingresar'}
                </Button>
              </form>
            </>
          )}
        </div>
      </main>
    </div>
  )
}

export default function LoginPage() {
  return (
    <Suspense fallback={<div className="min-h-svh bg-background" />}>
      <LoginFormInner />
    </Suspense>
  )
}
