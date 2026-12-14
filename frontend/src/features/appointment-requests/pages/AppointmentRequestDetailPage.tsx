import { useQuery } from '@tanstack/react-query'
import { Link, useLocation, useParams } from 'react-router-dom'
import type { ApiError } from '@/services/api/apiClient'
import TriageStatus from '../components/triage/TriageStatus'
import AppointmentProposalResponse from '../components/AppointmentProposalResponse'
import { useAppointmentRequestStatus } from '../hooks/useAppointmentRequestStatus'
import {
  allergyText, pregnancyStatuses, selectionText, appointmentRequestService, appointmentRequestsKey, appointmentRequestsPath,
  useAppointmentAccountId, visitTypes, type AppointmentRequestDetails,
} from '../services/appointmentRequestService'
import styles from '../AppointmentRequests.module.scss'

function RequestDetail({ accountId, requestId }: { accountId: string; requestId: string }) {
  const location = useLocation()
  const key = appointmentRequestsKey(accountId)
  const detail = useQuery<AppointmentRequestDetails, ApiError>({
    queryKey: [...key, 'detail', requestId],
    queryFn: ({ signal }) => appointmentRequestService.get(accountId, requestId, signal),
    gcTime: 0,
    retry: false,
  })
  const current = useAppointmentRequestStatus(accountId, requestId, detail.isSuccess)
  const statusDenied = current.error?.status === 401 || current.error?.status === 403 || current.error?.status === 404

  if (detail.isPending) return <p role="status">Loading request…</p>
  if (detail.isError) {
    return (
      <div>
        <p role="alert">{detail.error.status === 404 ? 'Appointment request not found.' :
          detail.error.message || 'Unable to load the appointment request.'}</p>
        <button type="button" disabled={detail.isFetching} onClick={() => void detail.refetch()}>Retry</button>
      </div>
    )
  }

  if (statusDenied) {
    return <p role="alert">{current.error?.status === 404 ? 'Appointment request not found.' :
      'This appointment request is unavailable for your current session.'}</p>
  }

  const { visitDetails, clinicalContext, appointmentPreferences } = detail.data
  const status = current.data?.status ?? detail.data.status

  return (
    <>
      {location.state?.saved === 'submitted' && <p role="status">Appointment request submitted.</p>}
      {location.state?.saved === 'draft' && <p role="status">Draft saved.</p>}
      <section className={styles.card}>
        <h2>Current status</h2>
        {current.data && <TriageStatus current={current.data} />}
        {current.data?.proposalPending && <p role="status">Checking appointment availability…</p>}
        {current.data?.proposalDiagnostic && <p role="status">{current.data.proposalDiagnostic}</p>}
        {current.isPending && <p role="status">Loading current status…</p>}
        <p className={styles.reference}>Reference {detail.data.requestId}</p>
        <p>Last updated {new Date(current.data?.updatedAt ?? detail.data.updatedAt).toLocaleString()}</p>
        {current.isError && <p role="alert">{current.data
          ? 'Unable to refresh the status. Showing the last known result.'
          : 'Unable to load the current status.'}</p>}
        <button type="button" disabled={current.isFetching} onClick={() => void current.refetch()}>
          {current.isFetching ? 'Refreshing status…' : current.isError ? 'Retry status check' : 'Refresh status'}
        </button>
        {status === 'Draft' && <div><Link to={appointmentRequestsPath + '/' + requestId + '/draft'}>Resume draft</Link></div>}
      </section>
      {current.data && (current.data.proposal || current.data.appointment) &&
        <AppointmentProposalResponse accountId={accountId} current={current.data} actionsEnabled={!current.isError} />}
      <section className={styles.card}>
        <h2>Visit</h2>
        <dl className={styles.details}>
          <div><dt>Visit type</dt><dd>{visitDetails.visitType ? visitTypes[visitDetails.visitType] : 'Not set'}</dd></div>
          <div><dt>Reason for visit</dt><dd>{visitDetails.reasonSelection.option?.name ?? visitDetails.reasonSelection.otherText ?? 'Not provided'}</dd></div>
          <div><dt>Symptoms</dt><dd>{selectionText(visitDetails.symptomSelection)}</dd></div>
          <div><dt>Duration in days</dt><dd>{visitDetails.durationInDays ?? 'Not provided'}</dd></div>
          <div><dt>Symptom onset</dt><dd>{visitDetails.symptomOnset ?? 'Not provided'}</dd></div>
        </dl>
      </section>
      <section className={styles.card}>
        <h2>Clinical context</h2>
        <dl className={styles.details}>
          <div><dt>Medical history</dt><dd>{selectionText(clinicalContext.medicalHistorySelection)}</dd></div>
          <div><dt>Current medications</dt><dd>{selectionText(clinicalContext.currentMedicationSelection)}</dd></div>
          <div><dt>Allergies</dt><dd>{allergyText(clinicalContext.allergyReport)}</dd></div>
          <div><dt>Pregnancy status</dt><dd>{clinicalContext.pregnancyStatus ? pregnancyStatuses[clinicalContext.pregnancyStatus] : 'Unanswered'}</dd></div>
        </dl>
      </section>
      <section className={styles.card}>
        <h2>Preferences</h2>
        <dl className={styles.details}>
          <div><dt>Earliest date</dt><dd>{appointmentPreferences.earliestDate ?? 'Not set'}</dd></div>
          <div><dt>Latest date</dt><dd>{appointmentPreferences.latestDate ?? 'Not set'}</dd></div>
          <div><dt>Time of day</dt><dd>{appointmentPreferences.preferredTimeOfDay}</dd></div>
          <div><dt>Preferred doctor</dt><dd>{appointmentPreferences.preferredDoctorName ??
            (appointmentPreferences.preferredDoctorId ? 'Previously selected doctor' : 'No preference')}</dd></div>
          <div><dt>Facility</dt><dd>{appointmentPreferences.preferredFacilityName ??
            (appointmentPreferences.preferredFacilityId ? 'Previously selected facility' : 'No preference')}</dd></div>
          <div><dt>Department</dt><dd>{appointmentPreferences.department ?? 'Not set'}</dd></div>
          <div><dt>Automated triage consent</dt><dd>{detail.data.triageConsentGranted ? 'Granted' : 'Not granted'}</dd></div>
        </dl>
      </section>
    </>
  )
}

export default function AppointmentRequestDetailPage() {
  const accountId = useAppointmentAccountId()
  const { requestId } = useParams()
  return (
    <section className={styles.page}>
      <header>
        <Link to={appointmentRequestsPath}>Back to appointment requests</Link>
        <h1>Appointment request</h1>
      </header>
      {accountId && requestId
        ? <RequestDetail key={accountId + ':' + requestId} accountId={accountId} requestId={requestId} />
        : <p role="alert">Unable to open this appointment request. Check your session and try again.</p>}
    </section>
  )
}
