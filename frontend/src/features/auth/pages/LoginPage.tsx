
import {
  Link,
  Navigate,
  useLocation,
} from 'react-router-dom'

import { useAuth } from '@/features/auth/hooks/useAuth'
import { useLogin } from '@/features/auth/hooks/useLogin'
import { getDashboardPath } from '@/features/auth/utils/getDashboardPath'

import LoginForm from '@/features/auth/components/LoginForm/LoginForm'
import { panel, pageTitle, textLink } from '@/components/uiClasses'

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
    return <p className="text-muted" role="status">Checking your session…</p>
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
    <section className={panel + ' space-y-6 sm:p-8'}>
      <div className="space-y-2">
        <h1 className={pageTitle}>Sign in to Healix</h1>
        <p className="text-sm text-muted">Enter the email and password for your account.</p>
      </div>

      <LoginForm
        onSubmit={handleLogin}
        isSubmitting={isSubmitting}
        error={error}
        onInputChange={clearError}
      />

      <p className="text-sm">
        <Link to="/" className={textLink}>Back to home</Link>
      </p>
    </section>
  )
}
