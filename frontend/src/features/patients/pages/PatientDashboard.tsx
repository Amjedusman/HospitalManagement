import { Link } from 'react-router-dom'
import { appointmentRequestsPath } from '@/features/appointment-requests/services/appointmentRequestService'

export default function PatientDashboard() {
  return (
    <section>
      <h1>Patient Dashboard</h1>
      <p>Welcome to your patient portal.</p>
      <Link to="/patient/profile">My profile</Link>
      <ul>
        <li><Link to={appointmentRequestsPath}>Appointment requests</Link></li>
        <li><Link to={appointmentRequestsPath + '/new'}>New appointment request</Link></li>
      </ul>
    </section>
  )
}
