
import { useState } from 'react'

import { useAuth } from '@/features/auth/hooks/useAuth'

import type { LoginRequest } from '@/features/auth/types/auth.types'

interface UseLoginReturn {
  submitLogin: (credentials: LoginRequest) => Promise<void>
  isSubmitting: boolean
  error: string | null
  clearError: () => void
}

function getErrorMessage(error: unknown): string {
  if (
    typeof error === 'object' &&
    error !== null &&
    'message' in error &&
    typeof error.message === 'string'
  ) {
    return error.message
  }

  return 'Unable to sign in. Please try again.'
}

export function useLogin(): UseLoginReturn {
  const { login } = useAuth()

  const [isSubmitting, setIsSubmitting] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const submitLogin = async (credentials: LoginRequest) => {
    setIsSubmitting(true)
    setError(null)

    try {
      await login(credentials)
    } catch (err) {
      setError(getErrorMessage(err))
      throw err
    } finally {
      setIsSubmitting(false)
    }
  }

  const clearError = () => setError(null)

  return {
    submitLogin,
    isSubmitting,
    error,
    clearError,
  }
}
