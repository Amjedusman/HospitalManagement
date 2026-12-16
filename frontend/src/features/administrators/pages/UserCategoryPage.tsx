import { Link, useLocation } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { DirectoryError, DirectoryPagination, DirectorySearch } from '@/features/user-management/components/DirectoryControls'
import { useDirectoryPage } from '@/features/user-management/hooks/useDirectoryPage'
import { badge, pageTitle, panel, textLink } from '@/components/uiClasses'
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
    <section className="grid min-w-0 gap-5">
      <Link className={textLink + ' w-fit text-sm'} to="/admin/dashboard">Back to Administrator dashboard</Link>
      <header className="flex flex-wrap items-center justify-between gap-3">
        <h1 className={pageTitle}>{category.label}</h1>
        {users.data && <span className={badge}>{users.data.counts[category.count]} total</span>}
      </header>
      <DirectorySearch search={search} onSearch={setSearch} />
      {users.isPending && <p role="status">Loading {category.label.toLowerCase()}…</p>}
      {users.isError && <DirectoryError retry={() => void users.refetch()} />}
      {users.data && <>
        {users.data.items.length === 0 ? <p className={panel + ' text-sm text-muted'} role="status">No matching users.</p> : (
          <div className="min-w-0 overflow-x-auto rounded-xl border border-line bg-white [&_table]:w-full [&_table]:min-w-[34rem] [&_table]:text-left [&_table]:text-sm [&_thead]:bg-brand-soft/65 [&_th]:px-4 [&_th]:py-3 [&_td]:px-4 [&_td]:py-3 [&_tbody_tr]:border-t [&_tbody_tr]:border-line" role="region" aria-label={category.label + ' directory'} tabIndex={0}>
            <table>
              <thead><tr><th scope="col">Name</th><th scope="col">Email</th><th scope="col">Created</th>
                {extra && <th scope="col">{extra}</th>}<th scope="col">Actions</th></tr></thead>
              <tbody>{users.data.items.map((user) => (
                <tr key={user.userId}>
                  <th scope="row">{user.profileId ? `${user.firstName ?? ''} ${user.lastName ?? ''}`.trim() : 'Profile unavailable'}</th>
                  <td>{user.email}</td>
                  <td>{new Date(user.createdAt).toLocaleDateString()}</td>
                  {extra && <td>{user.department ?? (staffRoles.find((entry) => entry.value === user.staffRole)?.label ?? user.staffRole) ?? '—'}</td>}
                  <td><Link className={textLink} to={{ pathname: `/admin/users/${category.slug}/${user.userId}`, search: location.search }}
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
