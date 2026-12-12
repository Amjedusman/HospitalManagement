
import { Outlet } from 'react-router-dom'
import styles from './layouts.module.scss'

export default function AuthLayout() {
  return (
    <main className={styles.authLayout}>
      <div className={styles.authContent}>
        <Outlet />
      </div>
    </main>
  )
}
