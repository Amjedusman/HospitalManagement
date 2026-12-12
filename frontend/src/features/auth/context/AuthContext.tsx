
import {
  createContext,
  useCallback,
  useEffect,
  useMemo,
  useState,
  useSyncExternalStore,
  type ReactNode,
} from 'react'

import {
  authService,
  restoreSession,
} from '@/features/auth/services/authService'

import { accessTokenStore } from '@/features/auth/services/accessTokenStore'

import type {
  AuthContextValue,
  AuthResponse,
  AuthStatus,
  AuthUser,
  LoginRequest,
} from '@/features/auth/types/auth.types'

export const AuthContext = createContext<AuthContextValue | undefined>(
  undefined,
)

interface AuthProviderProps {
  children: ReactNode
}

function mapAuthUser(response: AuthResponse): AuthUser {
  return {
    userId: response.userId,
    email: response.email,
    role: response.role,
  }
}

export function AuthProvider({ children }: AuthProviderProps) {
  const [user, setUser] = useState<AuthUser | null>(null)
  const [status, setStatus] = useState<AuthStatus>('loading')

  const accessToken = useSyncExternalStore(
    accessTokenStore.subscribe,
    accessTokenStore.get,
    accessTokenStore.get,
  )

  // Restore an existing session when the application starts.
  useEffect(() => {
    let isMounted = true

    async function initializeAuthentication() {
      const response = await restoreSession()

      if (!isMounted) return

      if (response) {
        setUser(mapAuthUser(response))
        setStatus('authenticated')
      } else {
        setUser(null)
        setStatus('unauthenticated')
      }
    }

    initializeAuthentication()

    return () => {
      isMounted = false
    }
  }, [])

  // If Axios cannot refresh the session, synchronize React state.
  useEffect(() => {
    if (status === 'authenticated' && !accessToken) {
      setUser(null)
      setStatus('unauthenticated')
    }
  }, [accessToken, status])

  const login = useCallback(async (credentials: LoginRequest) => {
    const response = await authService.login(credentials)

    accessTokenStore.set(response.accessToken, response.userId)
    setUser(mapAuthUser(response))
    setStatus('authenticated')
  }, [])

  const logout = useCallback(async () => {
    try {
      await authService.logout()
    } finally {
      accessTokenStore.clear()
      setUser(null)
      setStatus('unauthenticated')
    }
  }, [])

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      accessToken,
      status,
      isAuthenticated: status === 'authenticated',
      isLoading: status === 'loading',
      login,
      logout,
    }),
    [user, accessToken, status, login, logout],
  )

  return (
    <AuthContext.Provider value={value}>
      {children}
    </AuthContext.Provider>
  )
}
