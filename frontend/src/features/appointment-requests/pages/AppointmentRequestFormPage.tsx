import { useEffect, useRef } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { accessTokenStore } from '@/features/auth/services/accessTokenStore'
import type { ApiError } from '@/services/api/apiClient'
import AppointmentRequestForm from '../components/AppointmentRequestForm'
import { appointmentRequestStatusKey } from '../hooks/useAppointmentRequestStatus'
import {
  appointmentRequestService, appointmentRequestsKey, appointmentRequestsPath, useAppointmentAccountId,
  type AppointmentRequestDetails, type AppointmentRequestInput, type AppointmentRequestLifecycle, type PreferenceOptions,
} from '../services/appointmentRequestService'
import { errorNotice, pageTitle, secondaryButton, textLink } from '@/components/uiClasses'

const emptyDraft: AppointmentRequestInput = {
  visitDetails: {
    reasonSelection: { option: null, otherText: null },
    symptomSelection: { options: [], otherText: null },
    durationInDays: null, symptomOnset: null, visitType: null,
  },
  clinicalContext: {
    medicalHistorySelection: { options: [], otherText: null },
    currentMedicationSelection: { options: [], otherText: null },
    allergyReport: { status: null, options: [], otherText: null },
    pregnancyStatus: null,
  },
  appointmentPreferences: {
    earliestDate: null, latestDate: null, preferredTimeOfDay: 'Any', preferredDoctorId: null, preferredFacilityId: null,
    department: null,
  },
  triageConsentGranted: false,
}

interface WriteRequest {
  mode: 'draft' | 'submit'
  input: AppointmentRequestInput
  accuracyConfirmed: boolean
  signal: AbortSignal
}

function RequestEditor({ accountId, requestId, initial }: {
  accountId: string; requestId?: string; initial: AppointmentRequestInput
}) {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const pending = useRef<AbortController | null>(null)
  const queryKey = appointmentRequestsKey(accountId)

  const choices = useQuery<PreferenceOptions, ApiError>({
    queryKey: [...queryKey, 'options'],
    queryFn: ({ signal }) => appointmentRequestService.options(accountId, signal),
    gcTime: 0,
    retry: false,
  })

  const mutation = useMutation<AppointmentRequestLifecycle, ApiError, WriteRequest>({
    mutationFn: ({ mode, input, accuracyConfirmed, signal }) => mode === 'draft'
      ? appointmentRequestService.saveDraft(accountId, requestId, input, signal)
      : appointmentRequestService.submit(accountId, requestId, input, accuracyConfirmed, signal),
    gcTime: 0,
    retry: false,
    onSuccess: async (request, { mode, signal }) => {
      await queryClient.cancelQueries({ queryKey })
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: [...queryKey, 'list'], exact: true, refetchType: 'none' }),
        queryClient.invalidateQueries({ queryKey: [...queryKey, 'detail', request.requestId], exact: true, refetchType: 'none' }),
        queryClient.invalidateQueries({ queryKey: appointmentRequestStatusKey(accountId, request.requestId),
          exact: true, refetchType: 'none' }),
      ])
      if (signal.aborted || accessTokenStore.getAccountId() !== accountId) return

      navigate(appointmentRequestsPath + '/' + request.requestId, {
        replace: true,
        state: { saved: mode === 'submit' ? 'submitted' : 'draft' },
      })
    },
    onError: async (error, { mode, signal }) => {
      if (mode === 'submit' && error.status === null && error.code === 'request_timeout' &&
        !signal.aborted && accessTokenStore.getAccountId() === accountId) {
        await queryClient.invalidateQueries({ queryKey: [...queryKey, 'list'], exact: true, refetchType: 'none' })
      }
    },
    onSettled: () => { pending.current = null },
  })

  useEffect(() => () => pending.current?.abort(), [])

  const submissionTimedOut = mutation.variables?.mode === 'submit' &&
    mutation.error?.status === null && mutation.error.code === 'request_timeout'

  return (
    <>
      {submissionTimedOut && (
        <p className={errorNotice} role="alert">
          We couldn’t confirm whether your request was saved. Check <Link className={textLink} to={appointmentRequestsPath}>
            Appointment Requests
          </Link> before submitting again.
        </p>
      )}
      <AppointmentRequestForm
        accountId={accountId}
        initial={initial}
        options={choices.data}
        optionsPending={choices.isPending}
        optionsFailed={choices.isError}
        retryOptions={() => void choices.refetch()}
        busy={mutation.isPending ? mutation.variables.mode : null}
        error={submissionTimedOut ? null : mutation.error}
        onWrite={(mode, input, accuracyConfirmed) => {
          if (pending.current) return

          const controller = new AbortController()
          pending.current = controller
          mutation.mutate({ mode, input, accuracyConfirmed, signal: controller.signal })
        }}
      />
    </>
  )
}

function ExistingDraft({ accountId, requestId }: { accountId: string; requestId: string }) {
  const draft = useQuery<AppointmentRequestDetails, ApiError>({
    queryKey: [...appointmentRequestsKey(accountId), 'detail', requestId],
    queryFn: ({ signal }) => appointmentRequestService.get(accountId, requestId, signal),
    gcTime: 0,
    retry: false,
  })
  if (draft.isPending) return <p role="status">Loading draft…</p>
  if (draft.isError) {
    return (
      <div>
        <p role="alert">{draft.error.status === 404 ? 'Appointment request not found.' :
          draft.error.message || 'Unable to load the draft.'}</p>
        <button className={secondaryButton} type="button" disabled={draft.isFetching} onClick={() => void draft.refetch()}>Retry</button>
      </div>
    )
  }
  if (draft.data.status !== 'Draft') {
    return <p>This request can no longer be edited. <Link className={textLink} to={appointmentRequestsPath + '/' + requestId}>View request</Link></p>
  }

  // Copy only input properties so response-only fields can never enter a write payload.
  const initial: AppointmentRequestInput = {
    visitDetails: draft.data.visitDetails,
    clinicalContext: draft.data.clinicalContext,
    appointmentPreferences: {
      earliestDate: draft.data.appointmentPreferences.earliestDate,
      latestDate: draft.data.appointmentPreferences.latestDate,
      preferredTimeOfDay: draft.data.appointmentPreferences.preferredTimeOfDay,
      preferredFacilityId: draft.data.appointmentPreferences.preferredFacilityId,
      department: draft.data.appointmentPreferences.department,
      preferredDoctorId: draft.data.appointmentPreferences.department && draft.data.appointmentPreferences.preferredFacilityId
        ? draft.data.appointmentPreferences.preferredDoctorId : null,
    },
    triageConsentGranted: draft.data.triageConsentGranted,
  }
  return <>
    {draft.data.appointmentPreferences.preferredDoctorId && !initial.appointmentPreferences.preferredDoctorId &&
      <p role="status">Choose a facility and department to select a preferred doctor for this draft.</p>}
    <RequestEditor accountId={accountId} requestId={requestId} initial={initial} />
  </>
}

export default function AppointmentRequestFormPage() {
  const accountId = useAppointmentAccountId()
  const { requestId } = useParams()
  return (
    <section className="grid min-w-0 max-w-5xl gap-5">
      <header>
        <Link className={textLink} to={appointmentRequestsPath}>Back to appointment requests</Link>
        <h1 className={pageTitle}>{requestId ? 'Resume appointment request' : 'New appointment request'}</h1>
      </header>
      {!accountId
        ? <p role="alert">Your session changed. Sign out and sign back in to continue.</p>
        : requestId
          ? <ExistingDraft key={accountId + ':' + requestId} accountId={accountId} requestId={requestId} />
          : <RequestEditor key={accountId} accountId={accountId} initial={emptyDraft} />}
    </section>
  )
}
