import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { DirectoryError, DirectoryPagination, DirectorySearch } from '@/features/user-management/components/DirectoryControls'
import { useDirectoryPage } from '@/features/user-management/hooks/useDirectoryPage'
import { badge, pageTitle, panel, textLink } from '@/components/uiClasses'
import { listPatients, patientDirectoryKey } from '../services/patientDirectoryService'

export default function StaffPatientsPage() {
  const accountId = useAuth().user?.userId ?? ''
  const { search, page, setSearch, setPage } = useDirectoryPage()
  const patients = useQuery({
    queryKey: [...patientDirectoryKey(accountId), search, page],
    queryFn: ({ signal }) => listPatients(accountId, search, page, signal),
    enabled: !!accountId,
  })
  return (
    <section className="grid min-w-0 gap-5">
      <Link className={textLink + ' w-fit text-sm'} to="/staff/dashboard">Back to staff dashboard</Link>
      <header className="flex flex-wrap items-center justify-between gap-3">
        <h1 className={pageTitle}>All Patients</h1>
        {patients.data && <span className={badge}>{patients.data.totalCount} total</span>}
      </header>
      <DirectorySearch search={search} onSearch={setSearch} />
      {patients.isPending && <p role="status">Loading patients…</p>}
      {patients.isError && <DirectoryError retry={() => void patients.refetch()} />}
      {patients.data && <>
        {patients.data.items.length === 0 ? <p className={panel + ' text-sm text-muted'} role="status">No matching patients.</p> : (
          <div className="min-w-0 overflow-x-auto rounded-xl border border-line bg-white [&_table]:w-full [&_table]:min-w-[34rem] [&_table]:text-left [&_table]:text-sm [&_thead]:bg-brand-soft/65 [&_th]:px-4 [&_th]:py-3 [&_td]:px-4 [&_td]:py-3 [&_tbody_tr]:border-t [&_tbody_tr]:border-line" role="region" aria-label="Patient directory" tabIndex={0}>
            <table>
              <thead><tr><th scope="col">Name</th><th scope="col">Email</th>
                <th scope="col">Patient ID</th><th scope="col">Registered</th></tr></thead>
              <tbody>{patients.data.items.map((patient) => (
                <tr key={patient.patientId}>
                  <th scope="row">{patient.firstName} {patient.lastName}</th><td>{patient.email}</td>
                  <td>{patient.patientId}</td><td>{new Date(patient.registeredAt).toLocaleDateString()}</td>
                </tr>
              ))}</tbody>
            </table>
          </div>
        )}
        <DirectoryPagination page={page} hasMore={patients.data.hasMore} onPage={setPage} />
      </>}
    </section>
  )
}
