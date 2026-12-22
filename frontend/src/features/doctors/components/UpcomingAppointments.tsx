import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { errorNotice, panel, secondaryButton, sectionTitle } from '@/components/uiClasses'
import { DirectoryPagination } from '@/features/user-management/components/DirectoryControls'
import { listUpcomingAppointments, type DoctorAppointment } from '../services/doctorAppointmentService'

function AppointmentTimes({ start, end, facilityTimeZone }: Pick<DoctorAppointment, 'start' | 'end' | 'facilityTimeZone'>) {
  const options = { dateStyle: 'medium', timeStyle: 'short' } as const
  let timeZone = facilityTimeZone ?? 'UTC'
  let formatter: Intl.DateTimeFormat
  try {
    formatter = new Intl.DateTimeFormat(undefined, { ...options, timeZone })
  } catch {
    timeZone = 'UTC'
    formatter = new Intl.DateTimeFormat(undefined, { ...options, timeZone })
  }

  return <>
    <div><dt>Starts</dt><dd><time dateTime={start}>{formatter.format(new Date(start))}</time></dd></div>
    <div><dt>Ends</dt><dd><time dateTime={end}>{formatter.format(new Date(end))}</time></dd></div>
    <div><dt>Time zone</dt><dd>{timeZone}</dd></div>
  </>
}

export default function UpcomingAppointments({ accountId }: { accountId: string }) {
  const [page, setPage] = useState(1)
  const appointments = useQuery({
    queryKey: ['doctor-upcoming-appointments', accountId, page],
    queryFn: ({ signal }) => listUpcomingAppointments(accountId, page, signal),
    gcTime: 0,
    retry: false,
  })

  return (
    <section className={panel + ' min-w-0 space-y-4'} aria-labelledby="upcoming-appointments-title">
      <header className="flex flex-wrap items-center justify-between gap-2">
        <h2 id="upcoming-appointments-title" className={sectionTitle}>Upcoming appointments</h2>
        {!appointments.isError && <button type="button" className={secondaryButton} disabled={appointments.isFetching}
          onClick={() => void appointments.refetch()}>Refresh</button>}
      </header>
      {appointments.isPending && <p role="status">Loading appointments…</p>}
      {appointments.isError && (
        <div className={errorNotice} role="alert">
          <p>Upcoming appointments could not be loaded.</p>
          <button type="button" className={secondaryButton} disabled={appointments.isFetching}
            onClick={() => void appointments.refetch()}>Retry</button>
        </div>
      )}
      {appointments.data && !appointments.isError && <>
        {appointments.data.items.length === 0 ? (
          <p role="status" className="text-sm text-muted">
            {page === 1 ? 'No upcoming appointments.' : 'No appointments on this page.'}
          </p>
        ) : (
          <ul className="divide-y divide-line">
            {appointments.data.items.map((appointment) => (
              <li key={appointment.appointmentId} className="space-y-2 py-3">
                <h3 className="wrap-anywhere font-semibold">{appointment.patientName}</h3>
                <dl className="grid grid-cols-1 gap-x-4 gap-y-2 text-sm sm:grid-cols-2 lg:grid-cols-3 [&_dt]:text-muted [&_dd]:wrap-anywhere">
                  <AppointmentTimes start={appointment.start} end={appointment.end}
                    facilityTimeZone={appointment.facilityTimeZone} />
                  <div><dt>Visit type</dt><dd>{appointment.visitType === 'FollowUp' ? 'Follow-up' : appointment.visitType ?? 'Not recorded'}</dd></div>
                  <div><dt>Facility</dt><dd>{appointment.facility}</dd></div>
                  <div><dt>Room</dt><dd>{appointment.room ?? 'Not assigned'}</dd></div>
                </dl>
              </li>
            ))}
          </ul>
        )}
        {(page > 1 || appointments.data.hasMore) && (
          <DirectoryPagination page={page} hasMore={appointments.data.hasMore} onPage={setPage}
            label="Upcoming appointment pages" />
        )}
      </>}
    </section>
  )
}
