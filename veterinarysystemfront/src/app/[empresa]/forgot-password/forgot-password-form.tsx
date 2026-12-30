"use client";

import { useState } from "react";
import { ArrowLeft, Loader2 } from "lucide-react";

import { AuthCard, FormAlert } from "@/components/auth/auth-card";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { getAaxiosErrorMessage } from "@/helpers/error";
import Link from "@/lib/tenant-link";
import api from "@/services/api";

/** Pide el enlace de recuperación. La respuesta es siempre la misma, exista o no el correo (ADR 0003 §1). */
export function ForgotPasswordForm() {
  const [email, setEmail] = useState("");
  const [loading, setLoading] = useState(false);
  const [sent, setSent] = useState<string | null>(null);
  const [error, setError] = useState("");

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    setError("");
    setLoading(true);
    try {
      const { data } = await api.post<{ message: string }>("/auth/forgot-password", { email: email.trim() });
      setSent(data.message);
    } catch (err) {
      setError(getAaxiosErrorMessage(err));
    } finally {
      setLoading(false);
    }
  };

  return (
    <AuthCard
      title="Recuperar contraseña"
      description="Escribe el correo con el que inicias sesión y te enviaremos un enlace para crear una nueva."
    >
      {sent ? (
        <div className="space-y-4">
          <FormAlert tone="success">{sent}</FormAlert>
          <p className="text-sm text-muted-foreground">
            El enlace vence en 60 minutos y sirve una sola vez. Si no llega, revisa la carpeta de spam.
          </p>
        </div>
      ) : (
        <form className="space-y-4" onSubmit={submit} noValidate>
          <div className="space-y-1.5">
            <Label htmlFor="email">Correo</Label>
            <Input
              id="email"
              type="email"
              inputMode="email"
              autoComplete="username"
              autoCapitalize="none"
              spellCheck={false}
              autoFocus
              required
              value={email}
              onChange={(e) => setEmail(e.target.value)}
            />
          </div>
          {error && <FormAlert tone="error">{error}</FormAlert>}
          <Button type="submit" className="w-full" disabled={loading || !email.trim()}>
            {loading && <Loader2 className="mr-2 h-4 w-4 animate-spin" aria-hidden="true" />}
            {loading ? "Enviando…" : "Enviar enlace"}
          </Button>
        </form>
      )}
      <Link
        href="/login"
        className="inline-flex items-center gap-1 text-sm text-muted-foreground hover:text-foreground"
      >
        <ArrowLeft className="h-4 w-4" aria-hidden="true" /> Volver a iniciar sesión
      </Link>
    </AuthCard>
  );
}
