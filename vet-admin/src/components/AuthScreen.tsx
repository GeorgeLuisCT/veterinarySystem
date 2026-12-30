import type { ReactNode } from 'react'
import { PawPrint } from 'lucide-react'
import ThemeToggle from '@/components/ui/ThemeToggle'

/** Marco de las pantallas de cuenta sin sesión (recuperar y restablecer contraseña). */
export function AuthScreen({ title, description, children }: { title: string; description: string; children: ReactNode }) {
  return (
    <main className="relative flex min-h-svh items-center justify-center bg-background px-4 py-10">
      <div className="absolute top-4 right-4">
        <ThemeToggle />
      </div>
      <div className="w-full max-w-sm space-y-6">
        <div className="flex items-center gap-2.5">
          <span className="flex h-9 w-9 items-center justify-center rounded-lg bg-primary/15 text-primary">
            <PawPrint className="h-4 w-4" aria-hidden="true" />
          </span>
          <span className="text-sm font-semibold">Gaedet Vet · Administración</span>
        </div>
        <div className="space-y-1">
          <h1 className="text-2xl font-semibold tracking-tight">{title}</h1>
          <p className="text-sm text-muted-foreground">{description}</p>
        </div>
        {children}
      </div>
    </main>
  )
}
