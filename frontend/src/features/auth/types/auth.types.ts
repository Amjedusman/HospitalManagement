
export interface LoginRequest {
  email: string
  password: string
}

export interface AuthResponse {
  accessToken: string
  tokenType: 'Bearer'
  expiresInSeconds: number
  userId: string
  email: string
  role: string
}

export interface AuthUser {
  userId: string
  email: string
  role: string
}

export type AuthStatus =
  | 'loading'
  | 'authenticated'
  | 'unauthenticated'

export interface AuthContextValue {
  user: AuthUser | null
  accessToken: string | null
  status: AuthStatus
  isAuthenticated: boolean
  isLoading: boolean
  login: (credentials: LoginRequest) => Promise<void>
  logout: () => Promise<void>
}
