import { Link, useLocation } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { DirectoryError, DirectoryPagination, DirectorySearch } from '@/features/user-management/components/DirectoryControls'
import { useDirectoryPage } from '@/features/user-management/hooks/useDirectoryPage'
import styles from '@/features/user-management/UserManagement.module.scss'
import { staffRoles, userCategories } from '../userCategories'
import { userDirectoryKey, userDirectoryService } from '../services/userDirectoryService'

export default function UserCategoryPage({ category }: { category: (typeof userCategories)[number] }) {
  const accountId = useAuth().user?.userId ?? ''
  const location = useLocation()
  const { search, page, setSearch, setPage } = useDirectoryPage()
  const users = useQuery({
    queryKey: [...userDirectoryKey(accountId), category.role, search, page],
    queryFn: ({ signal }) => userDirectoryService.list(accountId, category.role, search, page, signal),
    enabled: !!accountId,
  })
  const extra = category.role === 'Doctor' ? 'Department' : category.role === 'StaffMember' ? 'Staff role' : null
  return (
    <section className={styles.page}>
      <Link className={styles.back} to="/admin/dashboard">Back to Administrator dashboard</Link>
      <header className={styles.header}>
        <h1>{category.label}</h1>
        {users.data && <span className={styles.badge}>{users.data.counts[category.count]} total</span>}
      </header>
      <DirectorySearch search={search} onSearch={setSearch} />
      {users.isPending && <p role="status">Loading {category.label.toLowerCase()}…</p>}
      {users.isError && <DirectoryError retry={() => void users.refetch()} />}
      {users.data && <>
        {users.data.items.length === 0 ? <p className={styles.empty} role="status">No matching users.</p> : (
          <div className={styles.tableRegion} role="region" aria-label={category.label + ' directory'} tabIndex={0}>
            <table>
              <thead><tr><th scope="col">Name</th><th scope="col">Email</th><th scope="col">Created</th>
                {extra && <th scope="col">{extra}</th>}<th scope="col">Actions</th></tr></thead>
              <tbody>{users.data.items.map((user) => (
                <tr key={user.userId}>
                  <th scope="row">{user.profileId ? `${user.firstName ?? ''} ${user.lastName ?? ''}`.trim() : 'Profile unavailable'}</th>
                  <td>{user.email}</td>
                  <td>{new Date(user.createdAt).toLocaleDateString()}</td>
                  {extra && <td>{user.department ?? (staffRoles.find((entry) => entry.value === user.staffRole)?.label ?? user.staffRole) ?? '—'}</td>}
                  <td><Link to={{ pathname: `/admin/users/${category.slug}/${user.userId}`, search: location.search }}
                    aria-label={`View details for ${user.email}`}>View details</Link></td>
                </tr>
              ))}</tbody>
            </table>
          </div>
        )}
        <DirectoryPagination page={page} hasMore={users.data.hasMore} onPage={setPage} />
      </>}
    </section>
  )
}
