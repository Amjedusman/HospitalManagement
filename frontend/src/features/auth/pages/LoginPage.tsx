
import {
  Link,
  Navigate,
  useLocation,
} from 'react-router-dom'

import { useAuth } from '@/features/auth/hooks/useAuth'
import { useLogin } from '@/features/auth/hooks/useLogin'
import { getDashboardPath } from '@/features/auth/utils/getDashboardPath'

import LoginForm from '@/features/auth/components/LoginForm/LoginForm'

export default function LoginPage() {
  const { user, isAuthenticated, isLoading } = useAuth()

  const {
    submitLogin,
    isSubmitting,
    error,
    clearError,
  } = useLogin()

  const location = useLocation()

  const from = (location.state as { from?: { pathname: string; search?: string; hash?: string } } | null)?.from
  const pathname = from?.pathname
  const returnLocation = typeof pathname === 'string' && pathname.startsWith('/') &&
    !pathname.startsWith('//') && !pathname.startsWith('/\\') ? from : undefined

  if (isLoading) {
    return <p>Checking your session...</p>
  }

  if (isAuthenticated) {
    return <Navigate to={returnLocation ?? (user ? getDashboardPath(user.role) : '/')} replace />
  }

  const handleLogin = async (email: string, password: string) => {
    try {
      await submitLogin({ email, password })
    } catch {
      // Error is managed by useLogin.
    }
  }

  return (
    <section
      style={{
        background: '#fff',
        padding: '2rem',
        borderRadius: '12px',
        boxShadow: '0 4px 20px rgb(0 0 0 / 6%)',
      }}
    >
      <h1>Welcome Back</h1>

      <p style={{ color: '#64748b', margin: '0.75rem 0 1.5rem' }}>
        Sign in to access your hospital portal.
      </p>

      <LoginForm
        onSubmit={handleLogin}
        isSubmitting={isSubmitting}
        error={error}
        onInputChange={clearError}
      />

      <p style={{ marginTop: '1.5rem', fontSize: '0.875rem' }}>
        <Link to="/">Back to Home</Link>
      </p>
    </section>
  )
}
