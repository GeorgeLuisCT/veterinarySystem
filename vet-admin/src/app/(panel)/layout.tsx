import type { ReactNode } from 'react'
import { AuthProvider } from '@/components/AuthContext'
import AdminShell from '@/components/AdminShell'

export default function PanelLayout({ children }: { children: ReactNode }) {
  return (
    <AuthProvider>
      <AdminShell>{children}</AdminShell>
    </AuthProvider>
  )
}
