'use client'

import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react'
import { platformApi, sessionApi } from '@/lib/api'
import type { AdminMe } from '@/lib/types'

interface AuthContextValue {
  me: AdminMe | null
  loading: boolean
  isOwner: boolean
  refresh: () => Promise<void>
  logout: () => Promise<void>
}

const AuthContext = createContext<AuthContextValue | null>(null)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [me, setMe] = useState<AdminMe | null>(null)
  const [loading, setLoading] = useState(true)

  const refresh = useCallback(async () => {
    try {
      const profile = await platformApi.me()
      setMe(profile)
    } catch {
      // 401 ya redirige a /login en api.ts
      setMe(null)
    } finally {
      setLoading(false)
    }
  }, [])

  useEffect(() => {
    void refresh()
  }, [refresh])

  const logout = useCallback(async () => {
    try {
      await sessionApi.logout()
    } finally {
      window.location.replace('/login')
    }
  }, [])

  return (
    <AuthContext.Provider
      value={{
        me,
        loading,
        isOwner: me?.role === 'OWNER',
        refresh,
        logout,
      }}
    >
      {children}
    </AuthContext.Provider>
  )
}

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth debe usarse dentro de AuthProvider')
  return ctx
}
