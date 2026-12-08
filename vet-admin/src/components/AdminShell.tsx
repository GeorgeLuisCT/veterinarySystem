'use client'

import Link from 'next/link'
import { usePathname } from 'next/navigation'
import { useState, type ReactNode } from 'react'
import {
  Activity,
  Building2,
  CreditCard,
  FileClock,
  LayoutDashboard,
  LogOut,
  Menu,
  Package,
  PawPrint,
  ShieldCheck,
  Users,
  X,
} from 'lucide-react'
import { useAuth } from './AuthContext'
import ThemeToggle from './ui/ThemeToggle'
import { Badge, Button, cn } from './ui/primitives'
import { ROLE_LABEL } from '@/lib/format'

interface NavItem {
  href: string
  label: string
  icon: typeof LayoutDashboard
  ownerOnly?: boolean
}

const NAV_ITEMS: NavItem[] = [
  { href: '/', label: 'Resumen', icon: LayoutDashboard },
  { href: '/clinics', label: 'Clínicas', icon: Building2 },
  { href: '/plans', label: 'Planes y módulos', icon: Package },
  { href: '/payments', label: 'Pagos', icon: CreditCard },
  { href: '/audit', label: 'Auditoría', icon: FileClock },
  { href: '/team', label: 'Equipo', icon: Users, ownerOnly: true },
  { href: '/account', label: 'Mi cuenta', icon: ShieldCheck },
  { href: '/system', label: 'Sistema', icon: Activity },
]

function isActivePath(pathname: string, href: string): boolean {
  if (href === '/') return pathname === '/'
  return pathname === href || pathname.startsWith(`${href}/`)
}

export default function AdminShell({ children }: { children: ReactNode }) {
  const pathname = usePathname()
  const { me, isOwner, logout } = useAuth()
  const [mobileOpen, setMobileOpen] = useState(false)

  const visibleItems = NAV_ITEMS.filter((item) => !item.ownerOnly || isOwner)
  const currentNav = visibleItems.find((item) => isActivePath(pathname, item.href))

  const sidebarContent = (
    <div className="flex h-full flex-col bg-sidebar text-sidebar-foreground">
      <div className="flex h-14 items-center justify-between border-b border-border px-4">
        <Link
          href="/"
          onClick={() => setMobileOpen(false)}
          className="flex items-center gap-2.5 font-semibold tracking-tight text-foreground"
        >
          <span className="flex h-8 w-8 items-center justify-center rounded-lg bg-primary/15 text-primary">
            <PawPrint className="h-4 w-4" aria-hidden="true" />
          </span>
          <span className="leading-tight">
            <span className="block text-sm font-semibold">Gaedet Vet</span>
            <span className="block text-[11px] font-normal text-muted-foreground">
              Administración
            </span>
          </span>
        </Link>
        <button
          type="button"
          onClick={() => setMobileOpen(false)}
          aria-label="Cerrar menú"
          className="inline-flex h-8 w-8 cursor-pointer items-center justify-center rounded-md text-muted-foreground hover:bg-muted lg:hidden"
        >
          <X className="h-4 w-4" />
        </button>
      </div>

      <nav aria-label="Navegación principal" className="flex-1 space-y-1 overflow-y-auto p-3">
        {visibleItems.map((item) => {
          const Icon = item.icon
          const active = isActivePath(pathname, item.href)
          return (
            <Link
              key={item.href}
              href={item.href}
              onClick={() => setMobileOpen(false)}
              className={cn(
                'flex items-center gap-2.5 rounded-md px-3 py-2 text-sm font-medium transition-colors',
                active
                  ? 'bg-accent text-accent-foreground'
                  : 'text-muted-foreground hover:bg-muted hover:text-foreground'
              )}
            >
              <Icon className="h-4 w-4 shrink-0" aria-hidden="true" />
              <span>{item.label}</span>
            </Link>
          )
        })}
      </nav>

      <div className="border-t border-border p-3">
        {me ? (
          <div className="space-y-2.5">
            <div className="flex items-start justify-between gap-2 px-1">
              <div className="min-w-0">
                <p className="truncate text-sm font-medium text-foreground">{me.name}</p>
                <p className="truncate text-xs text-muted-foreground">{me.email}</p>
              </div>
              <Badge tone={me.role === 'OWNER' ? 'info' : 'neutral'}>
                {ROLE_LABEL[me.role] ?? me.role}
              </Badge>
            </div>
            <Button
              variant="outline"
              size="sm"
              className="w-full justify-start"
              onClick={() => void logout()}
            >
              <LogOut className="h-3.5 w-3.5" aria-hidden="true" />
              Cerrar sesión
            </Button>
          </div>
        ) : (
          <div className="px-1 text-xs text-muted-foreground">Verificando sesión…</div>
        )}
      </div>
    </div>
  )

  return (
    <div className="flex min-h-screen bg-background text-foreground">
      {/* Sidebar escritorio */}
      <aside className="hidden w-60 shrink-0 border-r border-border lg:block">
        <div className="sticky top-0 h-screen">{sidebarContent}</div>
      </aside>

      {/* Drawer móvil */}
      {mobileOpen && (
        <div
          className="fixed inset-0 z-40 flex bg-foreground/40 lg:hidden"
          onMouseDown={(e) => {
            if (e.target === e.currentTarget) setMobileOpen(false)
          }}
        >
          <aside className="w-64 max-w-[80vw] border-r border-border">{sidebarContent}</aside>
        </div>
      )}

      {/* Contenido principal */}
      <div className="flex min-w-0 flex-1 flex-col">
        <header className="sticky top-0 z-20 flex h-14 shrink-0 items-center justify-between gap-3 border-b border-border bg-background px-4 sm:px-6">
          <div className="flex items-center gap-2.5 min-w-0">
            <button
              type="button"
              onClick={() => setMobileOpen(true)}
              aria-label="Abrir menú"
              className="inline-flex h-9 w-9 cursor-pointer items-center justify-center rounded-md border border-border bg-card text-muted-foreground hover:bg-muted lg:hidden"
            >
              <Menu className="h-4 w-4" />
            </button>
            <span className="truncate text-sm font-medium text-foreground">
              {currentNav?.label ?? 'Panel de administración'}
            </span>
          </div>
          <div className="flex items-center gap-2">
            {me && !me.totpEnabled && (
              <Link
                href="/account"
                className="hidden rounded-full border border-warning/30 bg-warning-soft px-2.5 py-1 text-xs font-medium text-warning-strong transition-opacity hover:opacity-90 sm:inline-flex"
              >
                Activar 2FA recomendado
              </Link>
            )}
            <ThemeToggle />
          </div>
        </header>

        <main className="flex-1 bg-background">{children}</main>
      </div>
    </div>
  )
}
