import type { AppointmentRequestStatus } from '../../services/appointmentRequestService'
import styles from '../../AppointmentRequests.module.scss'
import { triagePresentation } from './triagePresentation'

export default function TriageStatus({ current }: { current: AppointmentRequestStatus }) {
  const presentation = triagePresentation(current)

  if (presentation.emergency) {
    return (
      <div className={styles.emergencyStatus} role="alert">
        <h3 className={styles.statusTitle}>{presentation.title}</h3>
        <p>{presentation.message}</p>
        <p className={styles.emergencyGuidance}>
          {presentation.guidance}
        </p>
        {presentation.additionalGuidance && <p>{presentation.additionalGuidance}</p>}
      </div>
    )
  }

  return (
    <div role="status" aria-atomic="true">
      <h3 className={styles.statusTitle}>{presentation.title}</h3>
      {presentation.message && <p>{presentation.message}</p>}
    </div>
  )
}
