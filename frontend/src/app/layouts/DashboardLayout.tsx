
import { Link, Outlet, useNavigate } from 'react-router-dom'

import { useAuth } from '@/features/auth/hooks/useAuth'

import styles from './layouts.module.scss'

export default function DashboardLayout() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()

  const handleLogout = async () => {
    try {
      await logout()
    } finally {
      navigate('/login', { replace: true })
    }
  }

  return (
    <div className={styles.dashboardLayout}>
      <aside className={styles.dashboardSidebar}>
        <Link to="/" className={styles.sidebarBrand}>
          Hospital Portal
        </Link>

        <nav className={styles.sidebarNav}>
          <Link to="/dashboard">Dashboard</Link>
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
