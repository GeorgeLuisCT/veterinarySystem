import { LoginForm } from "@/app/[empresa]/login/components/login-form";

/**
 * Inicio de sesión con el mismo lenguaje visual del panel: colores del tema (también en modo oscuro), sin adornos animados.
 * En escritorio, a la izquierda va un panel con la clínica y a la derecha el formulario; en móvil, solo el formulario.
 */
export default function LoginPage() {
  return (
    <div className="min-h-svh bg-background text-foreground">
      <LoginForm />
    </div>
  );
}
