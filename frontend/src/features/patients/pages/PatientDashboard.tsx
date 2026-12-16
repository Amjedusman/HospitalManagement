import { ArrowRight, CalendarPlus, ClipboardList, UserRound } from 'lucide-react'
import { Link } from 'react-router-dom'
import { badge, errorNotice, linkedPanel, pageTitle, panel, primaryLink, secondaryButton, sectionTitle, textLink } from '@/components/uiClasses'
import { lifecycleLabel } from '@/features/appointment-requests/components/triage/triagePresentation'
import { useAppointmentRequestHistory } from '@/features/appointment-requests/hooks/useAppointmentRequestHistory'
import { appointmentRequestsPath, useAppointmentAccountId } from '@/features/appointment-requests/services/appointmentRequestService'

function LatestRequest({ accountId }: { accountId: string }) {
  const history = useAppointmentRequestHistory(accountId)

  if (history.isPending) return <p role="status" className="text-sm text-muted">Loading your latest request…</p>
  if (history.isError && !history.data) {
    return (
      <div className={errorNotice + ' space-y-3'}>
        <p role="alert">{history.error.message || 'Unable to load your appointment requests.'}</p>
        <button className={secondaryButton} type="button" disabled={history.isFetching} onClick={() => void history.refetch()}>Retry</button>
      </div>
    )
  }

  const requests = history.data ?? []
  if (!requests.length) return <p className="text-sm text-muted">You have no appointment requests yet.</p>

  const latest = requests.reduce((current, request) =>
    Date.parse(request.updatedAt) > Date.parse(current.updatedAt) ? request : current)

  const requestPath = appointmentRequestsPath + '/' + latest.requestId
  return (
    <div className="flex flex-wrap items-start justify-between gap-3">
      <div className="min-w-0 space-y-1">
        <Link className={textLink + ' wrap-anywhere'} to={requestPath}>{latest.reasonForVisit}</Link>
        <p className="text-sm text-muted">
          Updated <time dateTime={latest.updatedAt}>{new Date(latest.updatedAt).toLocaleString()}</time>
        </p>
      </div>
      <span className={badge}>{lifecycleLabel(latest.status)}</span>
    </div>
  )
}

export default function PatientDashboard() {
  const accountId = useAppointmentAccountId()

  return (
    <section className="grid min-w-0 gap-5" aria-labelledby="patient-dashboard-title">
      <header className="flex flex-wrap items-center justify-between gap-4 rounded-2xl bg-sidebar p-5 text-white sm:p-8">
        <div className="space-y-2">
          <h1 id="patient-dashboard-title" className={pageTitle + ' text-white'}>Patient dashboard</h1>
          <p className="max-w-lg text-sm text-teal-50/85">Manage your appointment requests and patient profile.</p>
        </div>
        <Link className={primaryLink} to={appointmentRequestsPath + '/new'}>
          <CalendarPlus size={18} aria-hidden="true" /> New appointment request
        </Link>
      </header>

      <section className={panel + ' space-y-4'} aria-labelledby="latest-request-title">
        <h2 className={sectionTitle} id="latest-request-title">Latest appointment request</h2>
        {accountId ? <LatestRequest key={accountId} accountId={accountId} />
          : <p className="text-sm text-muted" role="status">Checking your session…</p>}
      </section>

      <nav className="grid gap-4 sm:grid-cols-2" aria-label="Patient services">
        <Link className={linkedPanel + ' space-y-2'} to={appointmentRequestsPath}>
          <ClipboardList size={22} className="text-brand" aria-hidden="true" />
          <h2 className={sectionTitle}>Appointment requests <ArrowRight size={16} className="inline" aria-hidden="true" /></h2>
          <p className="text-sm text-muted">Resume a draft, check a request, or respond to a proposal.</p>
        </Link>
        <Link className={linkedPanel + ' space-y-2'} to="/patient/profile">
          <UserRound size={22} className="text-brand" aria-hidden="true" />
          <h2 className={sectionTitle}>My profile <ArrowRight size={16} className="inline" aria-hidden="true" /></h2>
          <p className="text-sm text-muted">Review your personal and contact details.</p>
        </Link>
      </nav>
    </section>
  )
}
