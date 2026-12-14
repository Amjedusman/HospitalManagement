import { useRef } from 'react'
import { useMutation, useQuery } from '@tanstack/react-query'
import { Link, useParams } from 'react-router-dom'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { DirectoryError } from '@/features/user-management/components/DirectoryControls'
import styles from '@/features/user-management/UserManagement.module.scss'
import { facilityManagementService as facilities } from '../services/facilityManagementService'

export function FacilitiesPage() {
  const account = useAuth().user?.userId ?? ''
  const list = useQuery({
    queryKey: ['facility-management', account, 'list'],
    queryFn: ({ signal }) => facilities.list(account, signal),
    enabled: !!account,
  })
  return <section className={styles.page}>
    <Link to="/admin/dashboard">Back to dashboard</Link>
    <h1>Facility management</h1>
    {list.isPending && <p role="status">Loading facilities…</p>}
    {list.isError && <DirectoryError retry={() => void list.refetch()} />}
    {list.data?.length === 0 && <p role="status">No facilities found.</p>}
    <div className={styles.cards}>
      {list.data?.map((facility) =>
        <Link className={styles.categoryCard} key={facility.id} to={facility.id}>
          <strong>{facility.name}</strong>
          <span>{[facility.city, facility.country].filter(Boolean).join(', ')}</span>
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

  return <section className={styles.page}>
    <Link to="/admin/facilities">Back to facilities</Link>
    <h1>{detail.data?.name ?? 'Facility details'}</h1>
    {detail.isPending && <p role="status">Loading facility…</p>}
    {detail.isError && <DirectoryError retry={() => void detail.refetch()} />}
    {detail.data && <>
      <p>{[detail.data.city, detail.data.country].filter(Boolean).join(', ')}</p>
      <section className={styles.panel} aria-busy={seed.isPending}>
        <h2>Availability</h2>
        <button type="button" className={styles.primary} onClick={confirmSeed} disabled={seed.isPending}>
          {seed.isPending ? 'Seeding availability…' : 'Seed availability'}
        </button>
        {seed.isError && <p role="alert">Availability could not be seeded. Check the scheduling settings and try again.</p>}
        {seed.data && <p role="status">
          {seed.data.firstDate} through {seed.data.lastDate} UTC. {seed.data.slotsCreated} created, {seed.data.slotsSkipped} skipped.
          {' '}{seed.data.doctorsProcessed} doctors, {seed.data.nursesProcessed} nurses, {seed.data.roomsProcessed} rooms processed.
        </p>}
      </section>
      <section className={styles.panel}>
        <h2>Doctors</h2>
        {doctors.isPending && <p role="status">Loading doctors…</p>}
        {doctors.isError && <DirectoryError retry={() => void doctors.refetch()} />}
        {doctors.data?.length === 0 && <p>No assigned doctors.</p>}
        <ul>{doctors.data?.map((row) => <li key={row.id}>{row.firstName} {row.lastName} · {row.department}</li>)}</ul>
      </section>
      <section className={styles.panel}>
        <h2>Nurses</h2>
        {nurses.isPending && <p role="status">Loading nurses…</p>}
        {nurses.isError && <DirectoryError retry={() => void nurses.refetch()} />}
        {nurses.data?.length === 0 && <p>No assigned nurses.</p>}
        <ul>{nurses.data?.map((row) => <li key={row.id}>{row.firstName} {row.lastName}</li>)}</ul>
      </section>
      <section className={styles.panel}>
        <h2>Rooms</h2>
        {rooms.isPending && <p role="status">Loading rooms…</p>}
        {rooms.isError && <DirectoryError retry={() => void rooms.refetch()} />}
        {rooms.data?.length === 0 && <p>No rooms.</p>}
        <ul>{rooms.data?.map((row) => <li key={row.id}>{row.name} · {row.roomType} · Capacity {row.capacity} · {row.isActive ? 'Active' : 'Inactive'}</li>)}</ul>
      </section>
    </>}
  </section>
}
