"use client";

import { useState } from "react";
import { useSearchParams } from "next/navigation";
import { Eye, EyeOff, Loader2 } from "lucide-react";

import { AuthCard, FormAlert } from "@/components/auth/auth-card";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { getAaxiosErrorMessage, getFieldErrors } from "@/helpers/error";
import Link from "@/lib/tenant-link";
import api from "@/services/api";

const MIN = 8;
const MAX = 128;

/** Crea la contraseña nueva con el token del enlace del correo (`?token=…`). Cierra todas las sesiones abiertas. */
export function ResetPasswordForm() {
  const token = useSearchParams().get("token") ?? "";
  const [password, setPassword] = useState("");
  const [confirm, setConfirm] = useState("");
  const [show, setShow] = useState(false);
  const [loading, setLoading] = useState(false);
  const [done, setDone] = useState<string | null>(null);
  const [error, setError] = useState("");

  const lengthError =
    password.length > 0 && (password.length < MIN || password.length > MAX)
      ? `La contraseña debe tener entre ${MIN} y ${MAX} caracteres`
      : "";
  const mismatch = confirm.length > 0 && confirm !== password ? "Las contraseñas no coinciden" : "";

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    if (lengthError || mismatch || !password) return;
    setError("");
    setLoading(true);
    try {
      const { data } = await api.post<{ message: string }>("/auth/reset-password", { token, newPassword: password });
      setDone(data.message);
    } catch (err) {
      setError(getFieldErrors(err).newPassword ?? getAaxiosErrorMessage(err));
    } finally {
      setLoading(false);
    }
  };

  if (!token) {
    return (
      <AuthCard title="Enlace incompleto" description="Abre el enlace completo que te llegó por correo.">
        <Link href="/forgot-password" className="text-sm font-medium text-primary underline-offset-4 hover:underline">
          Pedir un enlace nuevo
        </Link>
      </AuthCard>
    );
  }

  if (done) {
    return (
      <AuthCard title="Contraseña actualizada" description="Por seguridad cerramos las sesiones que tenías abiertas.">
        <FormAlert tone="success">{done}</FormAlert>
        <Button asChild className="w-full">
          <Link href="/login">Iniciar sesión</Link>
        </Button>
      </AuthCard>
    );
  }

  return (
    <AuthCard title="Crea tu nueva contraseña" description={`Usa entre ${MIN} y ${MAX} caracteres.`}>
      <form className="space-y-4" onSubmit={submit} noValidate>
        <div className="space-y-1.5">
          <Label htmlFor="password">Contraseña nueva</Label>
          <div className="relative">
            <Input
              id="password"
              type={show ? "text" : "password"}
              autoComplete="new-password"
              autoFocus
              required
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              aria-invalid={Boolean(lengthError)}
              aria-describedby={lengthError ? "password-error" : undefined}
              className="pr-10"
            />
            <button
              type="button"
              onClick={() => setShow((v) => !v)}
              className="absolute inset-y-0 right-0 flex w-10 cursor-pointer items-center justify-center text-muted-foreground hover:text-foreground"
              aria-label={show ? "Ocultar contraseña" : "Mostrar contraseña"}
            >
              {show ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
            </button>
          </div>
          {lengthError && (
            <p id="password-error" className="text-xs text-destructive">
              {lengthError}
            </p>
          )}
        </div>
        <div className="space-y-1.5">
          <Label htmlFor="confirm">Repite la contraseña</Label>
          <Input
            id="confirm"
            type={show ? "text" : "password"}
            autoComplete="new-password"
            required
            value={confirm}
            onChange={(e) => setConfirm(e.target.value)}
            aria-invalid={Boolean(mismatch)}
            aria-describedby={mismatch ? "confirm-error" : undefined}
          />
          {mismatch && (
            <p id="confirm-error" className="text-xs text-destructive">
              {mismatch}
            </p>
          )}
        </div>
        {error && (
          <div className="space-y-2">
            <FormAlert tone="error">{error}</FormAlert>
            <Link href="/forgot-password" className="text-sm font-medium text-primary underline-offset-4 hover:underline">
              Pedir un enlace nuevo
            </Link>
          </div>
        )}
        <Button
          type="submit"
          className="w-full"
          disabled={loading || !password || !confirm || Boolean(lengthError) || Boolean(mismatch)}
        >
          {loading && <Loader2 className="mr-2 h-4 w-4 animate-spin" aria-hidden="true" />}
          {loading ? "Guardando…" : "Guardar contraseña"}
        </Button>
      </form>
    </AuthCard>
  );
}
