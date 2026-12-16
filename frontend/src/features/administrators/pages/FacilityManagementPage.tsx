import { useRef } from 'react'
import { BedDouble, Building2, CalendarDays, HeartPulse, Stethoscope } from 'lucide-react'
import { useMutation, useQuery } from '@tanstack/react-query'
import { Link, useParams } from 'react-router-dom'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { DirectoryError } from '@/features/user-management/components/DirectoryControls'
import { badge, errorNotice, linkedPanel, pageTitle, panel, primaryButton, sectionTitle, successNotice, textLink } from '@/components/uiClasses'
import { facilityManagementService as facilities } from '../services/facilityManagementService'

export function FacilitiesPage() {
  const account = useAuth().user?.userId ?? ''
  const list = useQuery({
    queryKey: ['facility-management', account, 'list'],
    queryFn: ({ signal }) => facilities.list(account, signal),
    enabled: !!account,
  })
  return <section className="grid min-w-0 gap-5">
    <Link className={textLink} to="/admin/dashboard">Back to dashboard</Link>
    <h1 className={pageTitle}>Facility management</h1>
    {list.isPending && <p role="status">Loading facilities…</p>}
    {list.isError && <DirectoryError retry={() => void list.refetch()} />}
    {list.data?.length === 0 && <p className={panel + ' text-sm text-muted'} role="status">No facilities found.</p>}
    <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
      {list.data?.map((facility) =>
        <Link className={linkedPanel + ' grid content-start gap-2'} key={facility.id} to={facility.id}>
          <Building2 size={22} className="text-brand" aria-hidden="true" />
          <strong className="wrap-anywhere">{facility.name}</strong>
          <span className="wrap-anywhere text-sm text-muted">{[facility.city, facility.country].filter(Boolean).join(', ')}</span>
        </Link>)}
    </div>
  </section>
}

export function FacilityPage() {
  const { facilityId = '' } = useParams()
  const account = useAuth().user?.userId ?? ''
  const key = ['facility-management', account, facilityId]
  const enabled = !!account && !!facilityId
  const busy = useRef(false)
  const detail = useQuery({ queryKey: key, queryFn: ({ signal }) => facilities.detail(facilityId, account, signal), enabled })
  const doctors = useQuery({
    queryKey: [...key, 'doctors'], queryFn: ({ signal }) => facilities.clinicians(facilityId, 'doctors', account, signal), enabled,
  })
  const nurses = useQuery({
    queryKey: [...key, 'nurses'], queryFn: ({ signal }) => facilities.clinicians(facilityId, 'nurses', account, signal), enabled,
  })
  const rooms = useQuery({
    queryKey: [...key, 'rooms'], queryFn: ({ signal }) => facilities.rooms(facilityId, account, signal), enabled,
  })
  const seed = useMutation({
    mutationFn: () => facilities.seed(facilityId, account),
    retry: false,
    onSettled: () => { busy.current = false },
  })

  function confirmSeed() {
    if (busy.current || !window.confirm('Add missing availability for the configured booking window?')) return
    busy.current = true
    seed.mutate()
  }

  return <section className="grid min-w-0 gap-5">
    <Link className={textLink} to="/admin/facilities">Back to facilities</Link>
    <h1 className={pageTitle}>{detail.data?.name ?? 'Facility details'}</h1>
    {detail.isPending && <p role="status">Loading facility…</p>}
    {detail.isError && <DirectoryError retry={() => void detail.refetch()} />}
    {detail.data && <>
      <p className="text-sm text-muted">{[detail.data.city, detail.data.country].filter(Boolean).join(', ')}</p>
      <section className={panel + ' space-y-3'} aria-busy={seed.isPending}>
        <h2 className={sectionTitle + ' flex items-center gap-2'}>
          <CalendarDays size={20} className="text-brand" aria-hidden="true" /> Availability
        </h2>
        <button type="button" className={primaryButton} onClick={confirmSeed} disabled={seed.isPending}>
          {seed.isPending ? 'Seeding availability…' : 'Seed availability'}
        </button>
        {seed.isError && <p className={errorNotice} role="alert">Availability could not be seeded. Check the scheduling settings and try again.</p>}
        {seed.data && <div className={successNotice + ' space-y-1'} role="status">
          <p className="font-semibold">{seed.data.slotsCreated} slots created · {seed.data.slotsSkipped} skipped</p>
          <p>{seed.data.firstDate} through {seed.data.lastDate} UTC</p>
          <p>{seed.data.doctorsProcessed} doctors, {seed.data.nursesProcessed} nurses, {seed.data.roomsProcessed} rooms processed.</p>
        </div>}
      </section>
      <div className="grid gap-4 md:grid-cols-2">
        <section className={panel + ' space-y-3'}>
          <h2 className={sectionTitle + ' flex items-center gap-2'}><Stethoscope size={20} className="text-brand" aria-hidden="true" /> Doctors</h2>
          {doctors.isPending && <p role="status">Loading doctors…</p>}
          {doctors.isError && <DirectoryError retry={() => void doctors.refetch()} />}
          {doctors.data?.length === 0 && <p className="text-sm text-muted">No assigned doctors.</p>}
          <ul className="divide-y divide-line">{doctors.data?.map((row) => (
            <li key={row.id} className="flex flex-wrap items-center justify-between gap-2 py-2 text-sm">
              <span className="wrap-anywhere">{row.firstName} {row.lastName}</span>
              {row.department && <span className={badge}>{row.department}</span>}
            </li>
          ))}</ul>
        </section>
        <section className={panel + ' space-y-3'}>
          <h2 className={sectionTitle + ' flex items-center gap-2'}><HeartPulse size={20} className="text-brand" aria-hidden="true" /> Nurses</h2>
          {nurses.isPending && <p role="status">Loading nurses…</p>}
          {nurses.isError && <DirectoryError retry={() => void nurses.refetch()} />}
          {nurses.data?.length === 0 && <p className="text-sm text-muted">No assigned nurses.</p>}
          <ul className="divide-y divide-line">{nurses.data?.map((row) => (
            <li key={row.id} className="py-2 text-sm wrap-anywhere">{row.firstName} {row.lastName}</li>
          ))}</ul>
        </section>
      </div>
      <section className={panel + ' space-y-3'}>
        <h2 className={sectionTitle + ' flex items-center gap-2'}><BedDouble size={20} className="text-brand" aria-hidden="true" /> Rooms</h2>
        {rooms.isPending && <p role="status">Loading rooms…</p>}
        {rooms.isError && <DirectoryError retry={() => void rooms.refetch()} />}
        {rooms.data?.length === 0 && <p className="text-sm text-muted">No rooms.</p>}
        <ul className="divide-y divide-line">{rooms.data?.map((row) => (
          <li key={row.id} className="flex flex-wrap items-center justify-between gap-2 py-3 text-sm">
            <div className="min-w-0 wrap-anywhere">
              <p className="font-semibold">{row.name}</p>
              <p className="text-muted">{row.roomType} · Capacity {row.capacity}</p>
            </div>
            <span className={row.isActive ? badge : 'rounded-full bg-slate-100 px-2.5 py-1 text-xs font-medium text-muted'}>
              {row.isActive ? 'Active' : 'Inactive'}
            </span>
          </li>
        ))}</ul>
      </section>
    </>}
  </section>
}
