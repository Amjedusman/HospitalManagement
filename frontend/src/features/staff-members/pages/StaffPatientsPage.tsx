import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { DirectoryError, DirectoryPagination, DirectorySearch } from '@/features/user-management/components/DirectoryControls'
import { useDirectoryPage } from '@/features/user-management/hooks/useDirectoryPage'
import styles from '@/features/user-management/UserManagement.module.scss'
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
    <section className={styles.page}>
      <Link className={styles.back} to="/staff/dashboard">Back to staff dashboard</Link>
      <header className={styles.header}>
        <h1>All Patients</h1>
        {patients.data && <span className={styles.badge}>{patients.data.totalCount} total</span>}
      </header>
      <DirectorySearch search={search} onSearch={setSearch} />
      {patients.isPending && <p role="status">Loading patients…</p>}
      {patients.isError && <DirectoryError retry={() => void patients.refetch()} />}
      {patients.data && <>
        {patients.data.items.length === 0 ? <p className={styles.empty} role="status">No matching patients.</p> : (
          <div className={styles.tableRegion} role="region" aria-label="Patient directory" tabIndex={0}>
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
