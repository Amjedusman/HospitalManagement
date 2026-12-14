import { Link } from 'react-router-dom'
import styles from '@/features/user-management/UserManagement.module.scss'

export default function StaffDashboard() {
  return (
    <section className={styles.page}>
      <h1>Staff dashboard</h1>
      <div className={styles.cards}>
        <Link className={styles.categoryCard} to="/staff/patients">
          <h2>All Patients</h2><span>Search the patient directory</span>
        </Link>
        <Link className={styles.categoryCard} to="/staff/patients/register">
          <h2>Register Patient</h2><span>Create a patient account and profile</span>
        </Link>
      </div>
    </section>
  )
}
