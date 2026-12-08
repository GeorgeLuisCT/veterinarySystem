'use client'

import { useEffect, useState, type FormEvent } from 'react'
import QRCode from 'qrcode'
import { Check, Copy, Loader2, ShieldAlert, ShieldCheck } from 'lucide-react'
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
import { getErrorMessage, platformApi } from '@/lib/api'
import { formatDateTime, ROLE_LABEL } from '@/lib/format'
import type { TwoFactorSetup } from '@/lib/types'

export default function AccountPage() {
  const { me, loading, refresh } = useAuth()

  const [setup, setSetup] = useState<TwoFactorSetup | null>(null)
  const [qrDataUrl, setQrDataUrl] = useState('')
  const [code, setCode] = useState('')
  const [copied, setCopied] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  useEffect(() => {
    if (!setup) {
      setQrDataUrl('')
      return
    }
    QRCode.toDataURL(setup.otpAuthUri, { width: 200, margin: 1 })
      .then(setQrDataUrl)
      .catch(() => setQrDataUrl(''))
  }, [setup])

  const startSetup = async () => {
    setBusy(true)
    setError('')
    setNotice('')
    try {
      const res = await platformApi.setup2fa()
      setSetup(res)
      setCode('')
    } catch (err) {
      setError(getErrorMessage(err, 'No se pudo iniciar la configuración de 2FA.'))
    } finally {
      setBusy(false)
    }
  }

  const handleEnable = async (e: FormEvent) => {
    e.preventDefault()
    setBusy(true)
    setError('')
    setNotice('')
    try {
      await platformApi.enable2fa(code.trim())
      setSetup(null)
      setCode('')
      await refresh()
      setNotice('2FA activado. A partir de tu próximo inicio de sesión se pedirá el código de 6 dígitos.')
    } catch (err) {
      setError(getErrorMessage(err, 'Código inválido. Verifica la hora de tu dispositivo e intenta de nuevo.'))
    } finally {
      setBusy(false)
    }
  }

  const handleDisable = async (e: FormEvent) => {
    e.preventDefault()
    setBusy(true)
    setError('')
    setNotice('')
    try {
      await platformApi.disable2fa(code.trim())
      setCode('')
      await refresh()
      setNotice('Verificación en dos pasos desactivada.')
    } catch (err) {
      setError(getErrorMessage(err, 'No se pudo desactivar el 2FA.'))
    } finally {
      setBusy(false)
    }
  }

  const copySecret = async () => {
    if (!setup) return
    try {
      await navigator.clipboard.writeText(setup.secret)
      setCopied(true)
      setTimeout(() => setCopied(false), 2000)
    } catch {
      // fallback ignorado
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

      {/* Datos del perfil */}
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
              <Badge tone={me.role === 'OWNER' ? 'info' : 'neutral'}>
                {ROLE_LABEL[me.role] ?? me.role}
              </Badge>
            </dd>
          </div>
          <div>
            <dt className="text-xs text-muted-foreground">Último acceso</dt>
            <dd className="mt-0.5 text-foreground">{formatDateTime(me.lastLoginAt)}</dd>
          </div>
        </dl>
      </Card>

      {/* 2FA */}
      <Card className="space-y-4">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div className="flex items-center gap-2">
            {me.totpEnabled ? (
              <ShieldCheck className="h-5 w-5 text-success" />
            ) : (
              <ShieldAlert className="h-5 w-5 text-warning" />
            )}
            <h2 className="text-base font-semibold text-foreground">
              Verificación en dos pasos (2FA · TOTP)
            </h2>
          </div>
          <Badge tone={me.totpEnabled ? 'success' : 'warning'}>
            {me.totpEnabled ? 'Activo' : 'Inactivo'}
          </Badge>
        </div>

        <p className="text-sm text-muted-foreground">
          Protege el acceso al panel de administración con un código temporal de 6 dígitos generado
          por Google Authenticator, Authy o 1Password.
        </p>

        {!me.totpEnabled && !setup && (
          <div>
            <Button disabled={busy} onClick={() => void startSetup()}>
              {busy && <Loader2 className="h-4 w-4 animate-spin" />}
              Configurar 2FA
            </Button>
          </div>
        )}

        {!me.totpEnabled && setup && (
          <form onSubmit={handleEnable} className="space-y-4 border-t border-border pt-4">
            <p className="text-sm text-foreground">
              1. Escanea este código QR con tu aplicación autenticadora. 2. Ingresa el código de 6
              dígitos para confirmar la activación.
            </p>

            <div className="flex flex-col items-start gap-4 sm:flex-row sm:items-center">
              {qrDataUrl && (
                // eslint-disable-next-line @next/next/no-img-element
                <img
                  src={qrDataUrl}
                  alt="Código QR para configurar 2FA"
                  width={180}
                  height={180}
                  className="rounded-md border border-border bg-card p-1"
                />
              )}
              <div className="space-y-2 text-xs">
                <p className="font-medium text-foreground">¿No puedes escanear el QR?</p>
                <p className="text-muted-foreground">Ingresa esta clave manualmente en tu app:</p>
                <div className="flex items-center gap-2">
                  <code className="break-all rounded border border-border bg-muted px-2 py-1 font-mono text-xs text-foreground">
                    {setup.secret}
                  </code>
                  <Button
                    variant="outline"
                    size="sm"
                    onClick={() => void copySecret()}
                    aria-label="Copiar clave secreta"
                  >
                    {copied ? <Check className="h-3.5 w-3.5" /> : <Copy className="h-3.5 w-3.5" />}
                    {copied ? 'Copiada' : 'Copiar'}
                  </Button>
                </div>
              </div>
            </div>

            <Field label="Código de verificación (6 dígitos)" htmlFor="enable-code">
              <Input
                id="enable-code"
                inputMode="numeric"
                pattern="[0-9]{6}"
                maxLength={6}
                required
                placeholder="000000"
                className="max-w-[200px] font-mono text-center tracking-widest"
                value={code}
                onChange={(e) => setCode(e.target.value.replace(/\D/g, '').slice(0, 6))}
              />
            </Field>

            <div className="flex flex-wrap gap-2">
              <Button type="submit" disabled={busy || code.length !== 6}>
                {busy && <Loader2 className="h-4 w-4 animate-spin" />}
                Confirmar y activar 2FA
              </Button>
              <Button
                variant="outline"
                disabled={busy}
                onClick={() => {
                  setSetup(null)
                  setCode('')
                  setError('')
                }}
              >
                Cancelar
              </Button>
            </div>
          </form>
        )}

        {me.totpEnabled && (
          <form onSubmit={handleDisable} className="space-y-4 border-t border-border pt-4">
            <p className="text-sm text-foreground">
              El 2FA está activo en tu cuenta. Para desactivarlo, ingresa un código vigente de tu
              aplicación autenticadora.
            </p>
            <Field label="Código actual de 6 dígitos" htmlFor="disable-code">
              <Input
                id="disable-code"
                inputMode="numeric"
                pattern="[0-9]{6}"
                maxLength={6}
                required
                placeholder="000000"
                className="max-w-[200px] font-mono text-center tracking-widest"
                value={code}
                onChange={(e) => setCode(e.target.value.replace(/\D/g, '').slice(0, 6))}
              />
            </Field>
            <Button type="submit" variant="destructive" disabled={busy || code.length !== 6}>
              {busy && <Loader2 className="h-4 w-4 animate-spin" />}
              Desactivar 2FA
            </Button>
          </form>
        )}
      </Card>
    </PageContainer>
  )
}
