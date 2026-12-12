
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
    return <div>Checking permissions...</div>
  }

  if (!user || !allowedRoles.includes(user.role)) {
    return <Navigate to="/unauthorized" replace />
  }

  return <Outlet />
}
