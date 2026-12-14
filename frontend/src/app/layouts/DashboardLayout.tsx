
import { Link, NavLink, Outlet, useNavigate } from 'react-router-dom'

import { useAuth } from '@/features/auth/hooks/useAuth'
import { getDashboardPath } from '@/features/auth/utils/getDashboardPath'
import { userCategories } from '@/features/administrators/userCategories'
import { appointmentRequestsPath } from '@/features/appointment-requests/services/appointmentRequestService'

import styles from './layouts.module.scss'

export default function DashboardLayout() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const hasExpandedNavigation = ['Administrator', 'StaffMember', 'Patient'].includes(user?.role ?? '')
  const layoutClass = [
    styles.dashboardLayout,
    hasExpandedNavigation && styles.userManagementLayout,
    user?.role === 'Patient' && styles.patientLayout,
  ].filter(Boolean).join(' ')

  const handleLogout = async () => {
    try {
      await logout()
    } finally {
      navigate('/login', { replace: true })
    }
  }

  return (
    <div className={layoutClass}>
      <aside className={styles.dashboardSidebar}>
        <Link to="/" className={styles.sidebarBrand}>
          Hospital Portal
        </Link>

        <nav className={styles.sidebarNav}>
          {hasExpandedNavigation && user
            ? <NavLink to={getDashboardPath(user.role)}>Dashboard</NavLink>
            : <Link to="/dashboard">Dashboard</Link>}
          {user?.role === 'Patient' && <>
            <NavLink end to={appointmentRequestsPath}>Appointment requests</NavLink>
            <NavLink to={appointmentRequestsPath + '/new'}>New appointment request</NavLink>
            <NavLink to="/patient/profile">My profile</NavLink>
          </>}
          {user?.role === 'Administrator' && <>
            {userCategories.map((category) => <NavLink key={category.slug}
              to={`/admin/users/${category.slug}`}>{category.label}</NavLink>)}
            <NavLink to="/admin/register">Register user</NavLink>
            <NavLink to="/admin/facilities">Facility management</NavLink>
          </>}
          {user?.role === 'StaffMember' && <>
            <NavLink end to="/staff/patients">All Patients</NavLink>
            <NavLink to="/staff/patients/register">Register Patient</NavLink>
          </>}
        </nav>
      </aside>

      <div className={styles.dashboardMain}>
        <header className={styles.dashboardHeader}>
          <span>
            Hospital Management System
          </span>

          <div>
            <span>{user?.email}</span>

            <button type="button" onClick={handleLogout}>
              Logout
            </button>
          </div>
        </header>

        <main className={styles.dashboardContent}>
          <Outlet />
        </main>
      </div>
    </div>
  )
}
