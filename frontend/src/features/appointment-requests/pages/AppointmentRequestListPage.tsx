import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router-dom'
import type { ApiError } from '@/services/api/apiClient'
import { lifecycleLabel } from '../components/triage/triagePresentation'
import {
  appointmentRequestService, appointmentRequestsKey, appointmentRequestsPath,
  useAppointmentAccountId, type AppointmentRequestSummary,
} from '../services/appointmentRequestService'
import styles from '../AppointmentRequests.module.scss'

function RequestHistory({ accountId }: { accountId: string }) {
  const history = useQuery<AppointmentRequestSummary[], ApiError>({
    queryKey: [...appointmentRequestsKey(accountId), 'list'],
    queryFn: ({ signal }) => appointmentRequestService.list(accountId, signal),
    gcTime: 0,
    retry: false,
  })

  if (history.isPending) return <p role="status">Loading requests…</p>
  if (history.isError) {
    return (
      <div>
        <p role="alert">{history.error.message || 'Unable to load appointment requests.'}</p>
        <button type="button" disabled={history.isFetching} onClick={() => void history.refetch()}>Retry</button>
      </div>
    )
  }
  if (!history.data.length) return <p>You have no appointment requests yet.</p>

  return (
    <ul className={styles.list}>
      {history.data.map((request) => {
        const path = appointmentRequestsPath + '/' + request.requestId
        return (
          <li key={request.requestId} className={styles.card}>
            <Link to={path}>{request.reasonForVisit}</Link>
            <p>{lifecycleLabel(request.status)}</p>
            <p className={styles.reference}>{request.requestId}</p>
            <time dateTime={request.updatedAt}>{new Date(request.updatedAt).toLocaleString()}</time>
            {request.status === 'Draft' && <div><Link to={path + '/draft'}>Resume draft</Link></div>}
          </li>
        )
      })}
    </ul>
  )
}

export default function AppointmentRequestListPage() {
  const accountId = useAppointmentAccountId()
  return (
    <section className={styles.page}>
      <header>
        <h1>Appointment requests</h1>
        <Link to={appointmentRequestsPath + '/new'}>New appointment request</Link>
      </header>
      {accountId
        ? <RequestHistory key={accountId} accountId={accountId} />
        : <p role="alert">Your session changed. Sign out and sign back in to continue.</p>}
    </section>
  )
}
