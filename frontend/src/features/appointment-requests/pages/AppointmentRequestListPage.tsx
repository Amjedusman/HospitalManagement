import { CalendarPlus, ClipboardList } from 'lucide-react'
import { Link } from 'react-router-dom'
import { lifecycleLabel } from '../components/triage/triagePresentation'
import { appointmentRequestsPath, useAppointmentAccountId } from '../services/appointmentRequestService'
import { useAppointmentRequestHistory } from '../hooks/useAppointmentRequestHistory'
import { badge, errorNotice, pageTitle, panel, primaryLink, secondaryButton, textLink } from '@/components/uiClasses'

function RequestHistory({ accountId }: { accountId: string }) {
  const history = useAppointmentRequestHistory(accountId)

  if (history.isPending) return <p role="status">Loading requests…</p>
  if (history.isError) {
    return (
      <div className={errorNotice + ' space-y-3'}>
        <p role="alert">{history.error.message || 'Unable to load appointment requests.'}</p>
        <button className={secondaryButton} type="button" disabled={history.isFetching} onClick={() => void history.refetch()}>Retry</button>
      </div>
    )
  }
  if (!history.data.length) return (
    <div className={panel + ' space-y-2'}>
      <ClipboardList className="text-brand" aria-hidden="true" />
      <p className="font-semibold">You have no appointment requests yet.</p>
      <p className="text-sm text-muted">When you save a draft or submit a request, it will appear here.</p>
    </div>
  )

  return (
    <ul className="grid gap-3">
      {history.data.map((request) => {
        const path = appointmentRequestsPath + '/' + request.requestId
        return (
          <li key={request.requestId} className={panel + ' grid gap-2'}>
            <div className="flex flex-wrap items-start justify-between gap-2">
              <Link className={textLink + ' wrap-anywhere'} to={path}>{request.reasonForVisit}</Link>
              <span className={badge}>{lifecycleLabel(request.status)}</span>
            </div>
            <p className="wrap-anywhere text-xs text-muted">{request.requestId}</p>
            <time className="text-sm text-muted" dateTime={request.updatedAt}>{new Date(request.updatedAt).toLocaleString()}</time>
            {request.status === 'Draft' && <div><Link className={textLink} to={path + '/draft'}>Resume draft</Link></div>}
          </li>
        )
      })}
    </ul>
  )
}

export default function AppointmentRequestListPage() {
  const accountId = useAppointmentAccountId()
  return (
    <section className="grid min-w-0 max-w-5xl gap-5">
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div className="space-y-1">
          <h1 className={pageTitle}>Appointment requests</h1>
          <p className="text-sm text-muted">Review request updates and resume saved drafts.</p>
        </div>
        <Link className={primaryLink} to={appointmentRequestsPath + '/new'}>
          <CalendarPlus size={18} aria-hidden="true" /> New appointment request
        </Link>
      </header>
      {accountId
        ? <RequestHistory key={accountId} accountId={accountId} />
        : <p role="alert">Your session changed. Sign out and sign back in to continue.</p>}
    </section>
  )
}
