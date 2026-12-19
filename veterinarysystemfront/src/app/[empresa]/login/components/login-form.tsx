"use client";

import { useEffect, useState } from "react";
import { useRouter } from "@/lib/navigation";
import {
  ArrowLeft,
  Building2,
  CalendarDays,
  Check,
  Eye,
  EyeOff,
  Loader2,
  MapPin,
  PawPrint,
  Stethoscope,
  Warehouse,
} from "lucide-react";

import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { cn } from "@/lib/utils";
import { getAaxiosErrorMessage } from "@/helpers/error";
import PublicPortalService from "@/app/landing/service/public-portal-service";
import type { BranchResponse } from "@/app/[empresa]/dashboard/branche/types/branch-response";
import { selectBranch } from "@/app/[empresa]/dashboard/branche/services/select-branch";
import { resolveHomePage } from "@/services/preferences-service";
import { authUrl } from "@/services/session";
import Link from "@/lib/tenant-link";
import { getTenant, withTenant } from "@/services/tenant";
import { login } from "../services/auth-service";

const FEATURES = [
  { icon: CalendarDays, text: "Agenda, recepción y recordatorios" },
  { icon: Stethoscope, text: "Historia clínica, laboratorio, cirugía y hospitalización" },
  { icon: Warehouse, text: "Ventas, caja e inventario por sucursal" },
];

export function LoginForm() {
  const router = useRouter();
  const [companyName, setCompanyName] = useState<string | null>(null);

  // Paso 1: credenciales
  // La clínica sale de la ruta (/<clinica>/login); undefined = aún no se lee, null = la URL no trae una clínica válida.
  const [tenant, setTenant] = useState<string | null | undefined>(undefined);
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [showPassword, setShowPassword] = useState(false);
  const [loading, setLoading] = useState(false);
  const [impersonating, setImpersonating] = useState(false);
  const [error, setError] = useState("");

  // Paso 2: sucursal (solo si el usuario trabaja en más de una)
  const [branches, setBranches] = useState<BranchResponse[] | null>(null);
  const [branchId, setBranchId] = useState<number | null>(null);

  useEffect(() => {
    const currentTenant = getTenant();
    setTenant(currentTenant);

    // Impersonación desde el panel de superadmin: /<clínica>/login#impersonate=<token>
    const match = /^#impersonate=(.+)$/.exec(window.location.hash);
    if (match && currentTenant) {
      const token = decodeURIComponent(match[1]).trim();
      window.history.replaceState(null, "", window.location.pathname + window.location.search);
      if (token) {
        setImpersonating(true);
        // El BFF comprueba el token y lo guarda en la cookie HttpOnly de esta clínica.
        fetch(authUrl("impersonate", currentTenant), {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({ token }),
        })
          .then(async (response) => {
            if (response.ok) {
              window.location.replace(withTenant("/dashboard", currentTenant));
              return;
            }
            const body = await response.json().catch(() => null);
            setImpersonating(false);
            setError(body?.message ?? "No se pudo abrir la sesión de soporte.");
          })
          .catch(() => {
            setImpersonating(false);
            setError("No se pudo conectar con el servidor. Intenta de nuevo.");
          });
        return;
      }
    }
    PublicPortalService.getCompanyInfo()
      .then((data) => setCompanyName(data.name))
      .catch(() => setCompanyName(null));
  }, []);

  const enter = async (branch?: number) => {
    window.location.href = withTenant(await resolveHomePage(branch), getTenant());
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError("");
    setLoading(true);
    try {
      const data = await login(email.trim(), password);

      const list = (data.branches ?? []) as BranchResponse[];
      if (list.length > 1) {
        setBranches(list);
        setLoading(false);
        return;
      }
      if (list.length === 1) {
        await selectBranch(list[0].id);
        await enter(list[0].id);
        return;
      }
      router.push(await resolveHomePage());
    } catch (err) {
      setError(getAaxiosErrorMessage(err) || "Correo o contraseña incorrectos.");
      setLoading(false);
    }
  };

  const confirmBranch = async (id: number | null = branchId) => {
    if (!id) return;
    setLoading(true);
    setError("");
    try {
      await selectBranch(id);
      await enter(id);
    } catch (err) {
      setError(getAaxiosErrorMessage(err) || "No se pudo seleccionar la sucursal.");
      setLoading(false);
    }
  };

  const brand = companyName ?? "Tu veterinaria";

  if (impersonating) {
    return (
      <div className="flex min-h-svh items-center justify-center bg-background px-4 text-sm text-muted-foreground">
        <Loader2 className="mr-2 h-4 w-4 animate-spin" />
        Iniciando sesión de soporte…
      </div>
    );
  }

  return (
    <div className="grid min-h-svh lg:grid-cols-[minmax(0,5fr)_minmax(0,6fr)]">
      {/* Panel de la clínica (escritorio) */}
      <aside className="hidden flex-col justify-between border-r bg-sidebar p-10 lg:flex">
        <div className="flex items-center gap-3">
          <span className="flex h-10 w-10 items-center justify-center rounded-lg bg-primary/15 text-primary">
            <PawPrint className="h-5 w-5" />
          </span>
          <span className="text-lg font-semibold">{brand}</span>
        </div>

        <div className="max-w-md space-y-6">
          <div className="space-y-2">
            <h2 className="text-2xl font-semibold tracking-tight">Todo el día de tu clínica en un solo lugar</h2>
            <p className="text-sm text-muted-foreground">
              Pacientes, atención clínica, ventas e inventario conectados, para cada sucursal.
            </p>
          </div>
          <ul className="space-y-3">
            {FEATURES.map(({ icon: Icon, text }) => (
              <li key={text} className="flex items-center gap-3 text-sm">
                <span className="flex h-8 w-8 shrink-0 items-center justify-center rounded-md border bg-background text-primary">
                  <Icon className="h-4 w-4" />
                </span>
                {text}
              </li>
            ))}
          </ul>
        </div>

        <p className="text-xs text-muted-foreground">
          © {new Date().getFullYear()} {brand}
        </p>
      </aside>

      {/* Formulario */}
      <main className="flex items-center justify-center px-4 py-10 sm:px-8">
        <div className="w-full max-w-sm space-y-6">
          {/* Marca en móvil */}
          <div className="flex items-center gap-2 lg:hidden">
            <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-primary/15 text-primary">
              <PawPrint className="h-4 w-4" />
            </span>
            <span className="font-semibold">{brand}</span>
          </div>

          {branches === null ? (
            <>
              <div className="space-y-1">
                <h1 className="text-2xl font-semibold tracking-tight">Iniciar sesión</h1>
                <p className="text-sm text-muted-foreground">Ingresa con tu correo y contraseña.</p>
              </div>

              <form className="space-y-4" onSubmit={handleSubmit} noValidate>
                {tenant === null && (
                  <p role="alert" className="flex items-start gap-2 rounded-md border border-amber-500/40 bg-amber-500/10 px-3 py-2 text-sm">
                    <Building2 className="mt-0.5 h-4 w-4 shrink-0" />
                    No se pudo determinar la clínica desde esta dirección. Ingresa con el enlace de tu clínica
                    (por ejemplo, <span className="font-medium">{typeof window !== "undefined" ? window.location.host : ""}/tuclinica/login</span>).
                  </p>
                )}

                <div className="space-y-1.5">
                  <Label htmlFor="email">Correo</Label>
                  <Input
                    id="email"
                    type="email"
                    inputMode="email"
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                    required
                    autoComplete="username"
                    autoCapitalize="none"
                    spellCheck={false}
                    autoFocus
                  />
                </div>

                <div className="space-y-1.5">
                  <div className="flex items-center justify-between">
                    <Label htmlFor="password">Contraseña</Label>
                    <Link
                      href="/forgot-password"
                      className="text-xs text-muted-foreground underline-offset-4 hover:text-foreground hover:underline"
                    >
                      ¿Olvidaste tu contraseña?
                    </Link>
                  </div>
                  <div className="relative">
                    <Input
                      id="password"
                      type={showPassword ? "text" : "password"}
                      value={password}
                      onChange={(e) => setPassword(e.target.value)}
                      required
                      autoComplete="current-password"
                      className="pr-10"
                    />
                    <button
                      type="button"
                      onClick={() => setShowPassword((v) => !v)}
                      className="absolute inset-y-0 right-0 flex w-10 cursor-pointer items-center justify-center text-muted-foreground hover:text-foreground"
                      aria-label={showPassword ? "Ocultar contraseña" : "Mostrar contraseña"}
                    >
                      {showPassword ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                    </button>
                  </div>
                </div>

                {error && (
                  <p role="alert" className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive">
                    {error}
                  </p>
                )}

                <Button type="submit" className="w-full" disabled={loading || !tenant || !email.trim() || !password}>
                  {loading && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                  {loading ? "Ingresando…" : "Iniciar sesión"}
                </Button>
              </form>
            </>
          ) : (
            <>
              <div className="space-y-1">
                <button
                  type="button"
                  className="mb-2 inline-flex cursor-pointer items-center gap-1 text-sm text-muted-foreground hover:text-foreground"
                  onClick={() => {
                    setBranches(null);
                    setBranchId(null);
                    setError("");
                  }}
                >
                  <ArrowLeft className="h-4 w-4" /> Volver
                </button>
                <h1 className="text-2xl font-semibold tracking-tight">Elige la sucursal</h1>
                <p className="text-sm text-muted-foreground">Trabajas en varias sedes. ¿En cuál vas a trabajar ahora?</p>
              </div>

              <div role="radiogroup" aria-label="Sucursales" className="space-y-2">
                {branches.map((b) => {
                  const active = branchId === b.id;
                  return (
                    <button
                      key={b.id}
                      type="button"
                      role="radio"
                      aria-checked={active}
                      onClick={() => setBranchId(b.id)}
                      onDoubleClick={() => {
                        setBranchId(b.id);
                        void confirmBranch(b.id);
                      }}
                      className={cn(
                        "flex w-full cursor-pointer items-center gap-3 rounded-md border p-3 text-left transition-colors",
                        active ? "border-primary bg-primary/5 ring-1 ring-primary" : "hover:bg-muted/50"
                      )}
                    >
                      <span className="flex h-9 w-9 shrink-0 items-center justify-center rounded-md bg-muted text-muted-foreground">
                        <Building2 className="h-4 w-4" />
                      </span>
                      <span className="min-w-0 flex-1">
                        <span className="block font-medium">{b.name}</span>
                        <span className="flex items-center gap-1 truncate text-xs text-muted-foreground">
                          <MapPin className="h-3 w-3" /> {b.location || "Sin dirección"}
                        </span>
                      </span>
                      {active && <Check className="h-4 w-4 text-primary" />}
                    </button>
                  );
                })}
              </div>

              {error && (
                <p role="alert" className="rounded-md border border-destructive/40 bg-destructive/10 px-3 py-2 text-sm text-destructive">
                  {error}
                </p>
              )}

              <Button className="w-full" disabled={!branchId || loading} onClick={() => void confirmBranch()}>
                {loading && <Loader2 className="mr-2 h-4 w-4 animate-spin" />}
                Continuar
              </Button>
            </>
          )}
        </div>
      </main>
    </div>
  );
}
