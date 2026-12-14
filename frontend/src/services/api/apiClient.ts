
import axios, {
  AxiosError,
  CanceledError,
  type AxiosRequestConfig,
  type InternalAxiosRequestConfig,
} from 'axios'

import { env } from '@/config/env'
import { API_ENDPOINTS } from './apiEndpoints'

import { accessTokenStore } from '@/features/auth/services/accessTokenStore'
import { refreshAccessToken } from '@/features/auth/services/sessionRefresh'

export interface ApiError {
  message: string
  status: number | null
  errors: unknown
  code?: string
}

interface RetryableRequestConfig extends InternalAxiosRequestConfig {
  _retry?: boolean
  expectedAccountId?: string
  replayAfterRefresh?: boolean
}

export interface AccountScopedRequestConfig extends AxiosRequestConfig {
  expectedAccountId: string
  replayAfterRefresh?: boolean
}

export const apiClient = axios.create({
  baseURL: env.apiBaseUrl,
  timeout: 15_000,
  withCredentials: true,
  headers: {
    Accept: 'application/json',
  },
})

function normalizeApiError(error: AxiosError): ApiError {
  const responseData = error.response?.data as
    | Record<string, unknown>
    | undefined
  const timedOut = !error.response && (error.code === 'ECONNABORTED' || error.code === 'ETIMEDOUT')

  return {
    message:
      (typeof responseData?.message === 'string'
        ? responseData.message
        : typeof responseData?.detail === 'string'
          ? responseData.detail
          : typeof responseData?.title === 'string'
            ? responseData.title
            : error.message) || 'An unexpected error occurred.',

    status: error.response?.status ?? null,

    errors: responseData?.errors ?? null,
    code: timedOut ? 'request_timeout' : typeof responseData?.code === 'string' ? responseData.code : undefined,
  }
}

function isAuthenticationEndpoint(url?: string): boolean {
  if (!url) return false

  const requestPath = url.split('?')[0]

  return [
    API_ENDPOINTS.auth.login,
    API_ENDPOINTS.auth.refresh,
    API_ENDPOINTS.auth.logout,
  ].some((endpoint) => requestPath.endsWith(endpoint))
}

// Attach the current access token to outgoing requests.
apiClient.interceptors.request.use(
  (config: RetryableRequestConfig) => {
    if (config.expectedAccountId && config.expectedAccountId !== accessTokenStore.getAccountId()) {
      throw new CanceledError('The active account changed.')
    }

    const token = accessTokenStore.get()

    if (token) {
      config.headers.set(
        'Authorization',
        `Bearer ${token}`,
      )
    } else {
      config.headers.delete('Authorization')
    }

    return config
  },
)

// Handle expired access tokens and normalize API errors.
apiClient.interceptors.response.use(
  (response) => response,

  async (error: AxiosError) => {
    if (axios.isCancel(error)) {
      return Promise.reject(error)
    }

    const originalRequest =
      error.config as RetryableRequestConfig | undefined

    const shouldRefresh =
      error.response?.status === 401 &&
      originalRequest !== undefined &&
      !originalRequest._retry &&
      !isAuthenticationEndpoint(originalRequest.url)

    if (shouldRefresh) {
      if (originalRequest.expectedAccountId &&
          originalRequest.expectedAccountId !== accessTokenStore.getAccountId()) {
        return Promise.reject(new CanceledError('The active account changed.'))
      }

      originalRequest._retry = true

      try {
        const authResponse = await refreshAccessToken()

        if (originalRequest.expectedAccountId &&
            originalRequest.expectedAccountId !== authResponse.userId) {
          return Promise.reject(new CanceledError('The active account changed.'))
        }

        if (originalRequest.replayAfterRefresh === false) {
          return Promise.reject({
            ...normalizeApiError(error),
            message: 'Your session was renewed. Submit the form again.',
          })
        }

        originalRequest.headers.set(
          'Authorization',
          `Bearer ${authResponse.accessToken}`,
        )

        // Retry the original request with the new access token.
        return apiClient(originalRequest)
      } catch {
        // Refresh failure clears the token store.
      }
    }

    return Promise.reject(normalizeApiError(error))
  },
)
