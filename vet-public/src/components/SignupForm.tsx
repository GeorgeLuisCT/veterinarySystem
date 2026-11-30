'use client'

import Link from 'next/link'
import { useEffect, useState } from 'react'
import {
  AlertCircle,
  ArrowRight,
  Check,
  CheckCircle2,
  ChevronDown,
  ChevronUp,
  Loader2,
  XCircle,
} from 'lucide-react'
import { APP_DISPLAY_HOST, RESERVED_SLUGS, SLUG_REGEX, TRIAL_DAYS, clinicLoginUrl } from '@/lib/site'

interface SlugCheckState {
  status: 'idle' | 'checking' | 'available' | 'unavailable' | 'error'
  reason?: string | null
}

interface SignupResult {
  slug: string
  loginUrl: string
  trialEndsAt: string | null
}

function slugifyClinicName(name: string): string {
  return name
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '')
    .replace(/-{2,}/g, '-')
    .slice(0, 40)
}

function formatTrialDate(iso: string | null): string | null {
  if (!iso) return null
  const date = new Date(iso.endsWith('Z') ? iso : `${iso}Z`)
  if (Number.isNaN(date.getTime())) return null
  return date.toLocaleDateString('es-PE', {
    day: 'numeric',
    month: 'long',
    year: 'numeric',
  })
}

export default function SignupForm() {
  const [clinicName, setClinicName] = useState('')
  const [slug, setSlug] = useState('')
  const [slugManuallyEdited, setSlugManuallyEdited] = useState(false)
  const [adminName, setAdminName] = useState('')
  const [adminEmail, setAdminEmail] = useState('')
  const [adminUsername, setAdminUsername] = useState('admin')
  const [adminPassword, setAdminPassword] = useState('')
  const [confirmPassword, setConfirmPassword] = useState('')
  const [phone, setPhone] = useState('')
  const [ruc, setRuc] = useState('')
  const [branchName, setBranchName] = useState('')
  const [branchLocation, setBranchLocation] = useState('')
  const [showOptional, setShowOptional] = useState(false)
  const [acceptTerms, setAcceptTerms] = useState(false)

  const [slugCheck, setSlugCheck] = useState<SlugCheckState>({ status: 'idle' })
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)
  const [created, setCreated] = useState<SignupResult | null>(null)

  const handleClinicNameChange = (value: string) => {
    setClinicName(value)
    if (!slugManuallyEdited) {
      setSlug(slugifyClinicName(value))
    }
  }

  const handleSlugChange = (value: string) => {
    setSlugManuallyEdited(true)
    const cleaned = value.toLowerCase().replace(/[^a-z0-9-]/g, '').slice(0, 40)
    setSlug(cleaned)
  }

  // Verificación de disponibilidad de slug en vivo contra GET /api/public/signup/slug-available
  useEffect(() => {
    const trimmed = slug.trim().toLowerCase()
    if (!trimmed) {
      setSlugCheck({ status: 'idle' })
      return
    }
    if (!SLUG_REGEX.test(trimmed)) {
      setSlugCheck({
        status: 'unavailable',
        reason: 'Usa de 3 a 40 caracteres: letras minúsculas, números y guiones, empezando por una letra.',
      })
      return
    }
    if (RESERVED_SLUGS.has(trimmed)) {
      setSlugCheck({
        status: 'unavailable',
        reason: `«${trimmed}» es un nombre reservado del sistema.`,
      })
      return
    }

    const controller = new AbortController()
    setSlugCheck({ status: 'checking' })

    const timer = setTimeout(async () => {
      try {
        const res = await fetch(`/api/public/signup/slug-available?slug=${encodeURIComponent(trimmed)}`, {
          signal: controller.signal,
        })
        if (controller.signal.aborted) return
        if (res.status === 429) {
          setSlugCheck({ status: 'error', reason: 'Demasiadas consultas seguidas. Espera un momento.' })
          return
        }
        if (!res.ok) {
          setSlugCheck({ status: 'error', reason: 'No se pudo comprobar disponibilidad ahora.' })
          return
        }
        const data = (await res.json()) as { available: boolean; reason?: string | null }
        setSlugCheck({
          status: data.available ? 'available' : 'unavailable',
          reason: data.reason,
        })
      } catch {
        if (!controller.signal.aborted) {
          setSlugCheck({ status: 'error', reason: 'No se pudo comprobar disponibilidad ahora.' })
        }
      }
    }, 350)

    return () => {
      clearTimeout(timer)
      controller.abort()
    }
  }, [slug])

  const pwdHasLength = adminPassword.length >= 10
  const pwdHasUpper = /[A-Z]/.test(adminPassword)
  const pwdHasDigit = /[0-9]/.test(adminPassword)
  const pwdValid = pwdHasLength && pwdHasUpper && pwdHasDigit

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault()
    setError(null)

    const trimmedClinic = clinicName.trim()
    const normalizedSlug = slug.trim().toLowerCase()
    const trimmedAdminName = adminName.trim()
    const trimmedEmail = adminEmail.trim().toLowerCase()
    const trimmedUsername = adminUsername.trim()
    const trimmedRuc = ruc.trim()

    if (!trimmedClinic) {
      setError('Ingresa el nombre de tu clínica.')
      return
    }
    if (!SLUG_REGEX.test(normalizedSlug) || RESERVED_SLUGS.has(normalizedSlug)) {
      setError('Elige un identificador válido para la dirección de tu clínica.')
      return
    }
    if (slugCheck.status === 'unavailable') {
      setError(slugCheck.reason || 'Ese identificador no está disponible.')
      return
    }
    if (!trimmedAdminName) {
      setError('Ingresa tu nombre completo.')
      return
    }
    if (!/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(trimmedEmail)) {
      setError('Ingresa un correo electrónico válido.')
      return
    }
    if (!/^[a-zA-Z0-9._-]{3,60}$/.test(trimmedUsername)) {
      setError('El usuario administrador debe tener entre 3 y 60 caracteres (letras, números, punto, guion o guion bajo).')
      return
    }
    if (!pwdValid) {
      setError('La contraseña debe tener al menos 10 caracteres, una mayúscula y un número.')
      return
    }
    if (adminPassword !== confirmPassword) {
      setError('Las contraseñas no coinciden.')
      return
    }
    if (trimmedRuc && !/^\d{11}$/.test(trimmedRuc)) {
      setError('Si ingresas RUC, debe tener exactamente 11 dígitos.')
      return
    }
    if (!acceptTerms) {
      setError('Debes aceptar los términos de servicio y la política de privacidad.')
      return
    }

    setSubmitting(true)
    try {
      const res = await fetch('/api/public/signup', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          clinicName: trimmedClinic,
          slug: normalizedSlug,
          adminName: trimmedAdminName,
          adminEmail: trimmedEmail,
          adminUsername: trimmedUsername,
          adminPassword,
          phone: phone.trim() || undefined,
          ruc: trimmedRuc || undefined,
          branchName: branchName.trim() || undefined,
          branchLocation: branchLocation.trim() || undefined,
          acceptTerms,
        }),
      })

      const body = (await res.json().catch(() => null)) as
        | (SignupResult & { message?: string; error?: string })
        | null

      if (!res.ok) {
        setError(body?.message || body?.error || 'No se pudo completar el registro. Inténtalo nuevamente.')
        return
      }

      if (body?.slug && body?.loginUrl) {
        setCreated({
          slug: body.slug,
          loginUrl: body.loginUrl,
          trialEndsAt: body.trialEndsAt ?? null,
        })
      } else {
        setError('Respuesta inesperada del servidor. Intenta ingresar a tu clínica o contáctanos.')
      }
    } catch {
      setError('No pudimos conectarnos con el servidor. Verifica tu conexión e inténtalo de nuevo.')
    } finally {
      setSubmitting(false)
    }
  }

  if (created) {
    const targetUrl = clinicLoginUrl(created.loginUrl)
    const trialDate = formatTrialDate(created.trialEndsAt)

    return (
      <div className="mx-auto max-w-lg rounded-lg border border-border bg-card p-8 text-center shadow-xs">
        <div className="mx-auto mb-4 flex h-12 w-12 items-center justify-center rounded-full bg-success-soft text-success-strong">
          <CheckCircle2 className="h-6 w-6" aria-hidden="true" />
        </div>
        <h2 className="text-2xl font-semibold tracking-tight text-foreground">¡Tu clínica está lista!</h2>
        <p className="mt-2 text-sm leading-relaxed text-muted-foreground">
          Creamos el entorno de <strong className="font-semibold text-foreground">{clinicName}</strong> con{' '}
          {TRIAL_DAYS} días de prueba gratis y todos los módulos habilitados.
        </p>

        <div className="mt-6 space-y-2 rounded-lg border border-border bg-muted/50 p-4 text-left text-sm">
          <div className="flex items-center justify-between gap-2">
            <span className="text-muted-foreground">Dirección de tu clínica</span>
            <span className="font-mono text-xs font-semibold text-foreground">
              {APP_DISPLAY_HOST}/{created.slug}
            </span>
          </div>
          <div className="flex items-center justify-between gap-2">
            <span className="text-muted-foreground">Usuario administrador</span>
            <span className="font-mono text-xs font-semibold text-foreground">{adminUsername}</span>
          </div>
          {trialDate && (
            <div className="flex items-center justify-between gap-2">
              <span className="text-muted-foreground">Prueba gratis hasta</span>
              <span className="font-medium text-foreground">{trialDate}</span>
            </div>
          )}
        </div>

        <a
          href={targetUrl}
          className="mt-6 inline-flex w-full items-center justify-center gap-2 rounded-md bg-primary px-5 py-2.5 text-sm font-medium text-primary-foreground transition-opacity hover:opacity-90"
        >
          Ir a ingresar a mi clínica
          <ArrowRight className="h-4 w-4" aria-hidden="true" />
        </a>

        <p className="mt-3 text-xs text-muted-foreground">
          Guarda este enlace: podrás acceder siempre desde{' '}
          <span className="font-mono text-foreground">{APP_DISPLAY_HOST}/{created.slug}/login</span>.
        </p>
      </div>
    )
  }

  return (
    <form
      onSubmit={handleSubmit}
      noValidate
      className="mx-auto max-w-xl space-y-6 rounded-lg border border-border bg-card p-6 shadow-xs sm:p-8"
    >
      {/* Bloque 1: Datos de la clínica */}
      <fieldset className="space-y-4">
        <legend className="text-base font-semibold text-foreground">Datos de tu clínica</legend>

        <div>
          <label htmlFor="clinicName" className="mb-1.5 block text-sm font-medium text-foreground">
            Nombre de la clínica <span className="text-destructive">*</span>
          </label>
          <input
            id="clinicName"
            name="clinicName"
            type="text"
            required
            maxLength={120}
            value={clinicName}
            onChange={(e) => handleClinicNameChange(e.target.value)}
            placeholder="Ej. Veterinaria San Francisco"
            className="h-10 w-full rounded-md border border-input bg-background px-3 text-sm text-foreground placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring"
          />
        </div>

        <div>
          <label htmlFor="slug" className="mb-1.5 block text-sm font-medium text-foreground">
            Dirección web de tu clínica <span className="text-destructive">*</span>
          </label>
          <div className="flex items-center overflow-hidden rounded-md border border-input bg-background focus-within:ring-2 focus-within:ring-ring">
            <span className="shrink-0 border-r border-border bg-muted px-3 py-2 text-xs font-medium text-muted-foreground sm:text-sm">
              {APP_DISPLAY_HOST}/
            </span>
            <input
              id="slug"
              name="slug"
              type="text"
              required
              maxLength={40}
              autoCapitalize="none"
              spellCheck={false}
              value={slug}
              onChange={(e) => handleSlugChange(e.target.value)}
              placeholder="mi-clinica"
              className="h-10 min-w-0 flex-1 bg-transparent px-3 font-mono text-sm text-foreground placeholder:text-muted-foreground focus:outline-none"
            />
          </div>

          <div className="mt-1.5 flex min-h-5 items-center gap-1.5 text-xs">
            {slugCheck.status === 'idle' && (
              <span className="text-muted-foreground">
                Vista previa: <span className="font-mono text-foreground">{APP_DISPLAY_HOST}/{slug || 'tu-clinica'}</span>
              </span>
            )}
            {slugCheck.status === 'checking' && (
              <span className="inline-flex items-center gap-1.5 text-muted-foreground">
                <Loader2 className="h-3.5 w-3.5 animate-spin" />
                Comprobando disponibilidad…
              </span>
            )}
            {slugCheck.status === 'available' && (
              <span className="inline-flex items-center gap-1.5 text-success-strong">
                <CheckCircle2 className="h-3.5 w-3.5 shrink-0" />
                Disponible: <span className="font-mono font-medium">{APP_DISPLAY_HOST}/{slug}</span>
              </span>
            )}
            {slugCheck.status === 'unavailable' && (
              <span className="inline-flex items-center gap-1.5 text-danger-strong">
                <XCircle className="h-3.5 w-3.5 shrink-0" />
                {slugCheck.reason || 'Este identificador no está disponible.'}
              </span>
            )}
            {slugCheck.status === 'error' && (
              <span className="inline-flex items-center gap-1.5 text-warning-strong">
                <AlertCircle className="h-3.5 w-3.5 shrink-0" />
                {slugCheck.reason}
              </span>
            )}
          </div>
        </div>
      </fieldset>

      {/* Bloque 2: Administrador inicial */}
      <fieldset className="space-y-4 border-t border-border pt-6">
        <legend className="text-base font-semibold text-foreground">Cuenta del administrador</legend>

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <div>
            <label htmlFor="adminName" className="mb-1.5 block text-sm font-medium text-foreground">
              Tu nombre completo <span className="text-destructive">*</span>
            </label>
            <input
              id="adminName"
              name="adminName"
              type="text"
              required
              maxLength={120}
              value={adminName}
              onChange={(e) => setAdminName(e.target.value)}
              placeholder="Ej. Dra. Lucía Paredes"
              className="h-10 w-full rounded-md border border-input bg-background px-3 text-sm text-foreground placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring"
            />
          </div>

          <div>
            <label htmlFor="adminEmail" className="mb-1.5 block text-sm font-medium text-foreground">
              Correo electrónico <span className="text-destructive">*</span>
            </label>
            <input
              id="adminEmail"
              name="adminEmail"
              type="email"
              required
              maxLength={160}
              value={adminEmail}
              onChange={(e) => setAdminEmail(e.target.value)}
              placeholder="correo@miclinica.pe"
              className="h-10 w-full rounded-md border border-input bg-background px-3 text-sm text-foreground placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring"
            />
          </div>
        </div>

        <div>
          <label htmlFor="adminUsername" className="mb-1.5 block text-sm font-medium text-foreground">
            Usuario para ingresar <span className="text-destructive">*</span>
          </label>
          <input
            id="adminUsername"
            name="adminUsername"
            type="text"
            required
            maxLength={60}
            autoCapitalize="none"
            spellCheck={false}
            value={adminUsername}
            onChange={(e) => setAdminUsername(e.target.value.trim())}
            placeholder="admin"
            className="h-10 w-full rounded-md border border-input bg-background px-3 text-sm text-foreground placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring"
          />
          <p className="mt-1 text-xs text-muted-foreground">
            Lo usarás junto con tu contraseña para iniciar sesión en el panel.
          </p>
        </div>

        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <div>
            <label htmlFor="adminPassword" className="mb-1.5 block text-sm font-medium text-foreground">
              Contraseña <span className="text-destructive">*</span>
            </label>
            <input
              id="adminPassword"
              name="adminPassword"
              type="password"
              required
              autoComplete="new-password"
              value={adminPassword}
              onChange={(e) => setAdminPassword(e.target.value)}
              className="h-10 w-full rounded-md border border-input bg-background px-3 text-sm text-foreground focus:outline-none focus:ring-2 focus:ring-ring"
            />
          </div>

          <div>
            <label htmlFor="confirmPassword" className="mb-1.5 block text-sm font-medium text-foreground">
              Confirmar contraseña <span className="text-destructive">*</span>
            </label>
            <input
              id="confirmPassword"
              name="confirmPassword"
              type="password"
              required
              autoComplete="new-password"
              value={confirmPassword}
              onChange={(e) => setConfirmPassword(e.target.value)}
              className="h-10 w-full rounded-md border border-input bg-background px-3 text-sm text-foreground focus:outline-none focus:ring-2 focus:ring-ring"
            />
          </div>
        </div>

        <ul className="flex flex-wrap gap-x-4 gap-y-1 text-xs">
          {[
            { ok: pwdHasLength, label: 'Mínimo 10 caracteres' },
            { ok: pwdHasUpper, label: 'Una mayúscula' },
            { ok: pwdHasDigit, label: 'Un número' },
          ].map((rule) => (
            <li
              key={rule.label}
              className={`inline-flex items-center gap-1 ${rule.ok ? 'text-success-strong' : 'text-muted-foreground'}`}
            >
              <Check className="h-3.5 w-3.5" aria-hidden="true" />
              {rule.label}
            </li>
          ))}
        </ul>
      </fieldset>

      {/* Bloque 3: Datos opcionales (colapsable) */}
      <div className="border-t border-border pt-4">
        <button
          type="button"
          onClick={() => setShowOptional((v) => !v)}
          aria-expanded={showOptional}
          className="flex w-full items-center justify-between text-left text-sm font-medium text-foreground hover:text-primary"
        >
          <span>Datos adicionales de la clínica y sede (opcional)</span>
          {showOptional ? <ChevronUp className="h-4 w-4 text-muted-foreground" /> : <ChevronDown className="h-4 w-4 text-muted-foreground" />}
        </button>

        {showOptional && (
          <div className="mt-4 grid grid-cols-1 gap-4 sm:grid-cols-2">
            <div>
              <label htmlFor="phone" className="mb-1.5 block text-sm font-medium text-foreground">
                Teléfono / WhatsApp
              </label>
              <input
                id="phone"
                name="phone"
                type="tel"
                maxLength={30}
                value={phone}
                onChange={(e) => setPhone(e.target.value)}
                placeholder="987 654 321"
                className="h-10 w-full rounded-md border border-input bg-background px-3 text-sm text-foreground placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring"
              />
            </div>

            <div>
              <label htmlFor="ruc" className="mb-1.5 block text-sm font-medium text-foreground">
                RUC (11 dígitos)
              </label>
              <input
                id="ruc"
                name="ruc"
                type="text"
                inputMode="numeric"
                maxLength={11}
                value={ruc}
                onChange={(e) => setRuc(e.target.value.replace(/\D/g, '').slice(0, 11))}
                placeholder="20123456789"
                className="h-10 w-full rounded-md border border-input bg-background px-3 text-sm text-foreground placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring"
              />
            </div>

            <div>
              <label htmlFor="branchName" className="mb-1.5 block text-sm font-medium text-foreground">
                Nombre de la primera sucursal
              </label>
              <input
                id="branchName"
                name="branchName"
                type="text"
                maxLength={120}
                value={branchName}
                onChange={(e) => setBranchName(e.target.value)}
                placeholder="Sucursal principal"
                className="h-10 w-full rounded-md border border-input bg-background px-3 text-sm text-foreground placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring"
              />
            </div>

            <div>
              <label htmlFor="branchLocation" className="mb-1.5 block text-sm font-medium text-foreground">
                Dirección de la sucursal
              </label>
              <input
                id="branchLocation"
                name="branchLocation"
                type="text"
                maxLength={250}
                value={branchLocation}
                onChange={(e) => setBranchLocation(e.target.value)}
                placeholder="Av. Principal 123, Arequipa"
                className="h-10 w-full rounded-md border border-input bg-background px-3 text-sm text-foreground placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-ring"
              />
            </div>
          </div>
        )}
      </div>

      {/* Términos */}
      <div className="border-t border-border pt-4">
        <label className="flex cursor-pointer items-start gap-2.5 text-sm text-muted-foreground">
          <input
            type="checkbox"
            checked={acceptTerms}
            onChange={(e) => setAcceptTerms(e.target.checked)}
            className="mt-1 h-4 w-4 rounded-sm border-input accent-primary"
          />
          <span>
            Acepto los{' '}
            <Link href="/terminos" className="font-medium text-foreground underline hover:text-primary">
              Términos de servicio
            </Link>{' '}
            y la{' '}
            <Link href="/privacidad" className="font-medium text-foreground underline hover:text-primary">
              Política de privacidad
            </Link>
            .
          </span>
        </label>
      </div>

      {error && (
        <div role="alert" className="flex items-start gap-2 rounded-lg border border-destructive/30 bg-danger-soft p-3 text-sm text-danger-strong">
          <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" aria-hidden="true" />
          <span>{error}</span>
        </div>
      )}

      <button
        type="submit"
        disabled={submitting || slugCheck.status === 'checking'}
        className="flex w-full items-center justify-center gap-2 rounded-md bg-primary px-5 py-2.5 text-sm font-medium text-primary-foreground transition-opacity hover:opacity-90 disabled:opacity-60"
      >
        {submitting ? (
          <>
            <Loader2 className="h-4 w-4 animate-spin" />
            Creando tu clínica…
          </>
        ) : (
          <>
            Crear cuenta gratis ({TRIAL_DAYS} días)
            <ArrowRight className="h-4 w-4" aria-hidden="true" />
          </>
        )}
      </button>

      <p className="text-center text-xs text-muted-foreground">
        Sin tarjeta de crédito. Todos los módulos habilitados durante la prueba gratis.
      </p>
    </form>
  )
}
