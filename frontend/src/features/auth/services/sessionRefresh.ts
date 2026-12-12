
import axios from 'axios'

import { env } from '@/config/env'
import { API_ENDPOINTS } from '@/services/api/apiEndpoints'

import { accessTokenStore } from './accessTokenStore'

import type { AuthResponse } from '@/features/auth/types/auth.types'

let refreshPromise: Promise<AuthResponse> | null = null
let refreshEnabled = true

export function enableSessionRefresh(): void {
  refreshEnabled = true
}

export async function stopSessionRefresh(): Promise<void> {
  refreshEnabled = false

  // Let the browser finish applying any rotated cookie before sending logout.
  await refreshPromise?.catch(() => undefined)
}

export function refreshAccessToken(): Promise<AuthResponse> {
  if (!refreshEnabled) {
    return Promise.reject(new Error('The session has ended.'))
  }

  if (!refreshPromise) {
    const baseURL = env.apiBaseUrl.replace(/\/+$/, '')

    refreshPromise = axios
      .post<AuthResponse>(
        `${baseURL}${API_ENDPOINTS.auth.refresh}`,
        undefined,
        {
          withCredentials: true,
          timeout: 15_000,
          headers: {
            Accept: 'application/json',
          },
        },
      )
      .then(({ data }) => {
        accessTokenStore.set(data.accessToken, data.userId)
        return data
      })
      .catch((error) => {
        accessTokenStore.clear()
        throw error
      })
      .finally(() => {
        refreshPromise = null
      })
  }

  return refreshPromise
}
