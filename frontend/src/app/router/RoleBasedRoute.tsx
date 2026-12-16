
import { Navigate, Outlet } from 'react-router-dom'

import { useAuth } from '@/features/auth/hooks/useAuth'

interface RoleBasedRouteProps {
  allowedRoles: string[]
}

export default function RoleBasedRoute({
  allowedRoles,
}: RoleBasedRouteProps) {
  const { user, isLoading } = useAuth()

  if (isLoading) {
    return <p className="mx-auto max-w-7xl p-8 text-muted" role="status">Checking permissions…</p>
  }

  if (!user || !allowedRoles.includes(user.role)) {
    return <Navigate to="/unauthorized" replace />
  }

  return <Outlet />
}
