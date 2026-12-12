
import { apiClient } from '@/services/api/apiClient'
import { API_ENDPOINTS } from '@/services/api/apiEndpoints'

import {
  enableSessionRefresh,
  refreshAccessToken,
  stopSessionRefresh,
} from './sessionRefresh'

import type {
  AuthResponse,
  LoginRequest,
} from '@/features/auth/types/auth.types'

export const authService = {
  async login(credentials: LoginRequest): Promise<AuthResponse> {
    const response = await apiClient.post<AuthResponse>(
      API_ENDPOINTS.auth.login,
      credentials,
    )

    enableSessionRefresh()
    return response.data
  },

  async refresh(): Promise<AuthResponse> {
    return refreshAccessToken()
  },

  async logout(): Promise<void> {
    await stopSessionRefresh()
    await apiClient.post(API_ENDPOINTS.auth.logout)
  },
}

let sessionRestorePromise: Promise<AuthResponse | null> | null = null

export function restoreSession(): Promise<AuthResponse | null> {
  if (!sessionRestorePromise) {
    sessionRestorePromise = authService
      .refresh()
      .catch(() => null)
      .finally(() => {
        sessionRestorePromise = null
      })
  }

  return sessionRestorePromise
}
