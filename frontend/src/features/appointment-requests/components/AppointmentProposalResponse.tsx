import { useEffect, useRef, useState } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import type { ApiError } from '@/services/api/apiClient'
import AppointmentCancellation from './AppointmentCancellation'
import { appointmentRequestStatusKey } from '../hooks/useAppointmentRequestStatus'
import {
  appointmentRequestService, appointmentRequestsKey,
  type AppointmentRequestStatus, type ProposalAction, type ProposalSlot,
} from '../services/appointmentRequestService'
import { errorNotice, field, panel, primaryButton, secondaryButton, sectionTitle } from '@/components/uiClasses'

function dateTime(value: string, timeZone: string | null) {
  const options = { dateStyle: 'medium', timeStyle: 'short' } as const
  try {
    return new Intl.DateTimeFormat(undefined, { ...options, timeZone: timeZone ?? 'UTC' }).format(new Date(value))
  } catch {
    return new Date(value).toUTCString()
  }
}

function SlotDetails({ slot }: { slot: ProposalSlot }) {
  return (
    <dl className="grid gap-4 text-sm sm:grid-cols-2 [&_dt]:font-semibold [&_dd]:mt-1 [&_dd]:wrap-anywhere [&_dd]:text-muted">
      <div><dt>Facility</dt><dd>{slot.facility}</dd></div>
      <div><dt>Doctor</dt><dd>{slot.doctor}</dd></div>
      {slot.nurse && <div><dt>Nurse</dt><dd>{slot.nurse}</dd></div>}
      {slot.room && <div><dt>Room</dt><dd>{slot.room}</dd></div>}
      <div><dt>Starts</dt><dd>{dateTime(slot.start, slot.facilityTimeZone)}</dd></div>
      <div><dt>Ends</dt><dd>{dateTime(slot.end, slot.facilityTimeZone)}</dd></div>
      <div><dt>Time zone</dt><dd>{slot.facilityTimeZone ?? 'UTC'}</dd></div>
    </dl>
  )
}

export default function AppointmentProposalResponse({ accountId, current, actionsEnabled }: {
  accountId: string; current: AppointmentRequestStatus; actionsEnabled: boolean
}) {
  const queryClient = useQueryClient()
  const [reason, setReason] = useState('')
  const [elapsedExpiry, setElapsedExpiry] = useState<string>()
  const inFlight = useRef(false)
  const expiry = current.proposal?.expiresAt

  useEffect(() => {
    if (!expiry) return
    let timer: number
    const schedule = () => {
      const remaining = Date.parse(expiry) - Date.now()
      if (remaining <= 0 || !Number.isFinite(remaining)) setElapsedExpiry(expiry)
      else timer = window.setTimeout(schedule, Math.min(remaining, 2_147_483_647))
    }
    timer = window.setTimeout(schedule, 0)
    return () => window.clearTimeout(timer)
  }, [expiry])

  const mutation = useMutation<Awaited<ReturnType<typeof appointmentRequestService.respondToProposal>>, ApiError, ProposalAction>({
    mutationFn: (action) => appointmentRequestService.respondToProposal(accountId, current.requestId, action),
    retry: false,
    onSettled: async () => {
      const key = appointmentRequestsKey(accountId)
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: appointmentRequestStatusKey(accountId, current.requestId), exact: true }),
        queryClient.invalidateQueries({ queryKey: [...key, 'detail', current.requestId], exact: true }),
        queryClient.invalidateQueries({ queryKey: [...key, 'list'], exact: true }),
      ])
    },
  })

  function submit(action: ProposalAction) {
    if (inFlight.current || !actionsEnabled) return
    inFlight.current = true
    void mutation.mutateAsync(action).catch(() => undefined).finally(() => {
      inFlight.current = false
    })
  }

  if (current.appointment) {
    return (
      <section className={panel + ' space-y-3'}>
        <h2 className={sectionTitle}>Appointment details</h2>
        <SlotDetails slot={current.appointment.slot} />
        <AppointmentCancellation key={current.appointment.appointmentId} accountId={accountId}
          requestId={current.requestId} appointment={current.appointment} actionsEnabled={actionsEnabled} />
      </section>
    )
  }

  const proposal = current.proposal
  if (!proposal) return null
  const expired = proposal.status === 'Expired' || Boolean(expiry && elapsedExpiry === expiry)
  const disabled = mutation.isPending || !actionsEnabled

  return (
    <section className={panel + ' space-y-3'} aria-busy={mutation.isPending}>
      <h2 className={sectionTitle}>Proposed appointment</h2>
      <SlotDetails slot={proposal.slot} />
      <p className="text-sm text-muted">Proposal expiry {dateTime(proposal.expiresAt, proposal.slot.facilityTimeZone)}</p>
      {expired && proposal.canAccept && <p role="status">This proposal has expired.</p>}
      {proposal.rejectionReason && <p>Rejection reason {proposal.rejectionReason}</p>}
      {mutation.isError && <p className={errorNotice} role="alert">{mutation.error.code === 'confirmation_outcome_unknown'
        ? 'Confirmation could not be verified. Check the refreshed request status before trying again.'
        : mutation.error.message || 'Unable to submit your response.'}</p>}
      {mutation.isPending && <p role="status">Submitting your response…</p>}
      {(proposal.canAccept && !expired || proposal.canRequestAnotherSlot) && (
        <div className="flex flex-wrap items-center gap-2">
          {proposal.canAccept && !expired && <button type="button" className={primaryButton} disabled={disabled}
            onClick={() => submit({ type: 'accept' })}>Accept proposal</button>}
          {proposal.canRequestAnotherSlot && <button className={secondaryButton} type="button" disabled={disabled}
            onClick={() => submit({ type: 'request-another-slot' })}>Request another slot</button>}
        </div>
      )}
      {proposal.canReject && !expired && (
        <form className="grid gap-3 border-t border-line pt-4" onSubmit={(event) => {
          event.preventDefault()
          if (reason.trim()) submit({ type: 'reject', reason })
        }}>
          <label className="grid min-w-0 gap-1.5 text-sm font-medium">
            Reason for rejecting
            <textarea className={field + ' h-24 resize-y'} value={reason} maxLength={500} required disabled={disabled}
              onChange={(event) => setReason(event.target.value)} />
          </label>
          <div className="flex flex-wrap items-center gap-2">
            <button className={secondaryButton} type="submit" disabled={disabled || !reason.trim()}>Reject proposal</button>
          </div>
        </form>
      )}
    </section>
  )
}
