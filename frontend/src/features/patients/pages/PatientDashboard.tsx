import { Link } from 'react-router-dom'
import { appointmentRequestsPath } from '@/features/appointment-requests/services/appointmentRequestService'
import styles from './PatientDashboard.module.scss'

export default function PatientDashboard() {
  return (
    <section className={styles.dashboard} aria-labelledby="patient-dashboard-title">
      <header>
        <h1 id="patient-dashboard-title">Patient dashboard</h1>
        <p>Manage your appointment requests and patient profile.</p>
      </header>
      <nav className={styles.cards} aria-label="Patient services">
        <Link className={styles.primary} to={appointmentRequestsPath + '/new'}>
          <h2>New appointment request</h2>
          <p>Choose a facility and department and tell us about your visit.</p>
        </Link>
        <Link to={appointmentRequestsPath}>
          <h2>Appointment requests</h2>
          <p>Resume a draft, check a request, or respond to a proposal.</p>
        </Link>
        <Link to="/patient/profile">
          <h2>My profile</h2>
          <p>Review your personal and contact details.</p>
        </Link>
      </nav>
    </section>
  )
}
