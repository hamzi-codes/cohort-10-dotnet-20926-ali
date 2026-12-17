import { createContext, useCallback, useEffect, useMemo, useSyncExternalStore } from 'react'
import { authApi } from '../api/client'
import { clearSession, getSession, saveSession, subscribe } from './session'

// eslint-disable-next-line react-refresh/only-export-components
export const AuthContext = createContext(null)

export function AuthProvider({ children }) {
  const session = useSyncExternalStore(subscribe, getSession)
  const user = session?.user ?? null

  // Sign out as soon as the token expires.
  useEffect(() => {
    if (!session) return undefined
    const timer = setTimeout(clearSession, Date.parse(session.expiresAt) - Date.now())
    return () => clearTimeout(timer)
  }, [session])

  const login = useCallback(async (email, password) => saveSession(await authApi.login(email, password)), [])

  const register = useCallback(
    async (fullName, email, password) => saveSession(await authApi.register(fullName, email, password)),
    [],
  )

  const value = useMemo(
    () => ({ user, isAdmin: user?.role === 'Admin', login, register, logout: clearSession }),
    [user, login, register],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
