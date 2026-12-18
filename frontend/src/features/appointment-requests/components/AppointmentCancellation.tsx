import { useEffect, useRef, useState } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { errorNotice, secondaryButton, sectionTitle, successNotice } from '@/components/uiClasses'
import { accessTokenStore } from '@/features/auth/services/accessTokenStore'
import type { ApiError } from '@/services/api/apiClient'
import { appointmentRequestStatusKey } from '../hooks/useAppointmentRequestStatus'
import {
  appointmentRequestsKey, appointmentRequestService,
  type AppointmentRequestStatus, type PatientAppointment,
} from '../services/appointmentRequestService'

const cancelButton = secondaryButton + ' enabled:border-red-300 enabled:text-red-800 enabled:hover:bg-red-50'

export default function AppointmentCancellation({ accountId, requestId, appointment, actionsEnabled }: {
  accountId: string; requestId: string; appointment: PatientAppointment; actionsEnabled: boolean
}) {
  const queryClient = useQueryClient()
  const dialog = useRef<HTMLDialogElement>(null)
  const inFlight = useRef(false)
  const [elapsedCutoff, setElapsedCutoff] = useState<string>()
  const { appointmentId, cancellationCutoff, canCancel } = appointment
  const confirmed = appointment.status === 'Confirmed'
  const windowClosed = !canCancel || elapsedCutoff === cancellationCutoff
  const statusKey = appointmentRequestStatusKey(accountId, requestId)

  useEffect(() => {
    if (!confirmed || !canCancel) return
    let timer: number
    function checkCutoff() {
      const remaining = Date.parse(cancellationCutoff) - Date.now()
      if (remaining < 0) setElapsedCutoff(cancellationCutoff)
      else if (Number.isFinite(remaining))
        timer = window.setTimeout(checkCutoff, Math.min(remaining + 1, 2_147_483_647))
    }
    timer = window.setTimeout(checkCutoff, 0)
    return () => window.clearTimeout(timer)
  }, [confirmed, canCancel, cancellationCutoff])

  const cancellation = useMutation<
    Awaited<ReturnType<typeof appointmentRequestService.cancelAppointment>>, ApiError
  >({
    mutationFn: () => appointmentRequestService.cancelAppointment(accountId, appointmentId),
    retry: false,
    onSuccess: async (result) => {
      await queryClient.cancelQueries({ queryKey: statusKey, exact: true })
      if (accessTokenStore.getAccountId() !== accountId) return

      queryClient.setQueryData<AppointmentRequestStatus>(statusKey, (current) => {
        if (current?.appointment?.appointmentId !== appointmentId) return current
        return {
          ...current,
          updatedAt: result.cancelledAt,
          patientStage: 'AppointmentCancelled',
          appointment: {
            ...current.appointment,
            status: result.status,
            cancelledAt: result.cancelledAt,
            canCancel: false,
          },
        }
      })
    },
    onSettled: async () => {
      if (accessTokenStore.getAccountId() !== accountId) return
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: statusKey, exact: true }),
        queryClient.invalidateQueries({ queryKey: [...appointmentRequestsKey(accountId), 'detail', requestId], exact: true }),
      ])
    },
  })

  function confirmCancellation() {
    if (inFlight.current || !confirmed || !actionsEnabled || windowClosed) return
    inFlight.current = true
    dialog.current?.close()
    void cancellation.mutateAsync().catch(() => undefined).finally(() => {
      inFlight.current = false
    })
  }

  return (
    <>
      {cancellation.isSuccess && <p className={successNotice} role="status">Appointment cancelled.</p>}
      {cancellation.isPending && <p role="status">Cancelling appointment…</p>}
      {cancellation.isError && appointment.status !== 'Cancelled' && (
        <p className={errorNotice} role="alert">
          {cancellation.error.status === null
            ? 'The cancellation could not be verified. Check the refreshed appointment status.'
            : cancellation.error.message}
        </p>
      )}
      {confirmed && (
        <div className="space-y-2 border-t border-line pt-4">
          <button type="button" className={cancelButton} aria-haspopup="dialog"
            disabled={!actionsEnabled || windowClosed || cancellation.isPending}
            onClick={() => dialog.current?.showModal()}>
            Cancel appointment
          </button>
          {windowClosed && <p className="text-sm text-muted">The 24-hour cancellation window has closed.</p>}
        </div>
      )}
      <dialog ref={dialog} aria-label="Cancel appointment?"
        className="m-auto w-[calc(100%-2rem)] max-w-md rounded-xl border border-line bg-white p-5 text-ink shadow-lg backdrop:bg-black/40">
        <h3 className={sectionTitle}>Cancel appointment?</h3>
        <p className="mt-2 text-sm text-muted">Are you sure you want to cancel? This will make the appointment’s time slot available again.</p>
        <div className="mt-5 flex flex-wrap justify-end gap-2">
          <button type="button" className={secondaryButton} onClick={() => dialog.current?.close()}>Keep appointment</button>
          <button type="button" className={cancelButton} disabled={!confirmed || !actionsEnabled || windowClosed || cancellation.isPending}
            onClick={confirmCancellation}>Confirm cancellation</button>
        </div>
      </dialog>
    </>
  )
}
