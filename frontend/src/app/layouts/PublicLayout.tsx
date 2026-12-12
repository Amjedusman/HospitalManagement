
import { Link, Outlet } from 'react-router-dom'
import styles from './layouts.module.scss'

export default function PublicLayout() {
  return (
    <div className={styles.publicLayout}>
      <header className={styles.publicHeader}>
        <Link to="/" className={styles.brand}>
          Hospital Portal
        </Link>

        <nav className={styles.navLinks}>
          <Link to="/">Home</Link>
          <Link to="/login">Login</Link>
        </nav>
      </header>

      <main className={styles.mainContent}>
        <Outlet />
      </main>
    </div>
  )
}
