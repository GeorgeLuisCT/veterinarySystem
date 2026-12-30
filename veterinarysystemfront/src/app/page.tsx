"use client";

import { useState } from "react";
import { useRouter } from "next/navigation";
import { ArrowRight, PawPrint } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { normalizeTenant } from "@/services/tenant";

const PUBLIC_SITE_URL = (
  process.env.NEXT_PUBLIC_PUBLIC_SITE_URL ||
  (process.env.NODE_ENV === "development" ? "http://localhost:3101" : "https://vet.gaedet.com")
).replace(/\/$/, "");
const PUBLIC_SIGNUP_URL = PUBLIC_SITE_URL.endsWith("/registro")
  ? PUBLIC_SITE_URL
  : `${PUBLIC_SITE_URL}/registro`;

/**
 * Raíz de la app (`vet-app.gaedet.com/`): cada clínica entra por su propio enlace (`/<clínica>`). Si alguien llega
 * aquí sin él, puede escribir el código una vez y se le lleva al login de su clínica.
 */
export default function Home() {
  const router = useRouter();
  const [code, setCode] = useState("");
  const [error, setError] = useState("");

  const submit = (e: React.FormEvent) => {
    e.preventDefault();
    const slug = normalizeTenant(code);
    if (!slug) {
      setError("Revisa el código: solo letras minúsculas, números y guiones.");
      return;
    }
    router.push(`/${slug}/login`);
  };

  return (
    <main className="flex min-h-svh items-center justify-center bg-background px-4 text-foreground">
      <div className="w-full max-w-sm space-y-6">
        <div className="flex items-center gap-2">
          <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-primary/15 text-primary">
            <PawPrint className="h-4 w-4" />
          </span>
          <span className="font-semibold">Gaedet Vet</span>
        </div>
        <div className="space-y-1">
          <h1 className="text-2xl font-semibold tracking-tight">Ingresa a tu clínica</h1>
          <p className="text-sm text-muted-foreground">
            Usa el enlace que te dio tu clínica o escribe su código.
          </p>
        </div>
        <form className="space-y-4" onSubmit={submit} noValidate>
          <div className="space-y-1.5">
            <Label htmlFor="code">Código de la clínica</Label>
            <Input
              id="code"
              value={code}
              onChange={(e) => {
                setCode(e.target.value.trim().toLowerCase());
                setError("");
              }}
              placeholder="ej. coryvet"
              autoCapitalize="none"
              spellCheck={false}
              autoFocus
            />
          </div>
          {error && (
            <p role="alert" className="text-sm text-destructive">
              {error}
            </p>
          )}
          <Button type="submit" className="w-full" disabled={!code}>
            Continuar <ArrowRight className="ml-2 h-4 w-4" />
          </Button>
        </form>
        <p className="border-t border-border pt-4 text-center text-sm text-muted-foreground">
          ¿Aún no tienes cuenta?{" "}
          <a href={PUBLIC_SIGNUP_URL} className="font-medium text-foreground underline underline-offset-4 hover:text-primary">
            Prueba gratis
          </a>
        </p>
      </div>
    </main>
  );
}
