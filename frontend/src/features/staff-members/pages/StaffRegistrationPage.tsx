import { Link } from 'react-router-dom'
import { useAuth } from '@/features/auth/hooks/useAuth'
import RegistrationForm from '@/features/user-management/components/RegistrationForm'
import styles from '@/features/user-management/UserManagement.module.scss'

export default function StaffRegistrationPage() {
  const accountId = useAuth().user?.userId
  return (
    <section className={styles.page}>
      <Link className={styles.back} to="/staff/dashboard">Back to staff dashboard</Link>
      <h1>Register patient</h1>
      <div className={styles.panel}>
        {accountId && <RegistrationForm key={accountId} accountId={accountId} role="Patient" label="Patient" />}
      </div>
    </section>
  )
}
