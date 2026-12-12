
import { Link, Navigate } from 'react-router-dom'

import { useAuth } from '@/features/auth/hooks/useAuth'
import { getDashboardPath } from '@/features/auth/utils/getDashboardPath'

export default function HomePage() {
  const { isLoading, isAuthenticated, user } = useAuth()

  if (isLoading) {
    return <p role="status">Restoring your session...</p>
  }

  if (isAuthenticated) {
    return <Navigate to={user ? getDashboardPath(user.role) : '/unauthorized'} replace />
  }

  return (
    <section style={{ padding: '4rem 2rem', textAlign: 'center' }}>
      <h1>Welcome to Hospital Management</h1>

      <p style={{ margin: '1rem 0', color: '#64748b' }}>
        A centralized portal for patients and healthcare professionals.
      </p>

      <Link to="/login">
        Go to Login
      </Link>
    </section>
  )
}
