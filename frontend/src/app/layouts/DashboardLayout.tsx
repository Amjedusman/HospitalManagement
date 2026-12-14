
import { Link, NavLink, Outlet, useNavigate } from 'react-router-dom'

import { useAuth } from '@/features/auth/hooks/useAuth'
import { getDashboardPath } from '@/features/auth/utils/getDashboardPath'
import { userCategories } from '@/features/administrators/userCategories'

import styles from './layouts.module.scss'

export default function DashboardLayout() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const showsUserManagement = user?.role === 'Administrator' || user?.role === 'StaffMember'

  const handleLogout = async () => {
    try {
      await logout()
    } finally {
      navigate('/login', { replace: true })
    }
  }

  return (
    <div className={showsUserManagement
      ? `${styles.dashboardLayout} ${styles.userManagementLayout}`
      : styles.dashboardLayout}>
      <aside className={styles.dashboardSidebar}>
        <Link to="/" className={styles.sidebarBrand}>
          Hospital Portal
        </Link>

        <nav className={styles.sidebarNav}>
          {user?.role === 'Administrator' || user?.role === 'StaffMember'
            ? <NavLink to={getDashboardPath(user.role)}>Dashboard</NavLink>
            : <Link to="/dashboard">Dashboard</Link>}
          {user?.role === 'Administrator' && <>
            {userCategories.map((category) => <NavLink key={category.slug}
              to={`/admin/users/${category.slug}`}>{category.label}</NavLink>)}
            <NavLink to="/admin/register">Register user</NavLink>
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
