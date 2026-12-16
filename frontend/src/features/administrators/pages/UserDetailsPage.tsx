import { Link, useLocation, useParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { DirectoryError } from '@/features/user-management/components/DirectoryControls'
import { pageTitle, panel, sectionTitle, textLink } from '@/components/uiClasses'
import { staffRoles, userCategories } from '../userCategories'
import { userDirectoryKey, userDirectoryService } from '../services/userDirectoryService'

export default function UserDetailsPage({ category }: { category: (typeof userCategories)[number] }) {
  const { userId = '' } = useParams()
  const accountId = useAuth().user?.userId ?? ''
  const location = useLocation()
  const details = useQuery({
    queryKey: [...userDirectoryKey(accountId), 'details', userId],
    queryFn: ({ signal }) => userDirectoryService.details(accountId, userId, signal),
    enabled: !!accountId && !!userId,
  })
  const user = details.data?.user
  const roleLabel = userCategories.find((entry) => entry.role === user?.role)?.label
  return (
    <section className="grid min-w-0 gap-5">
      <Link className={textLink + ' w-fit text-sm'} to={{ pathname: `/admin/users/${category.slug}`, search: location.search }}>Back to {category.label.toLowerCase()}</Link>
      <h1 className={pageTitle}>User details</h1>
      {details.isPending && <p role="status">Loading user details…</p>}
      {details.isError && (details.error && 'status' in details.error && details.error.status === 404
        ? <p className={panel + ' text-sm text-muted'} role="status">User not found.</p>
        : <DirectoryError retry={() => void details.refetch()} />)}
      {user && <div className={panel + ' space-y-3'}>
        <h2 className={sectionTitle}>{user.profileId ? `${user.firstName ?? ''} ${user.lastName ?? ''}`.trim() : user.email}</h2>
        {!user.profileId && <p role="status">Profile unavailable</p>}
        <dl className="grid gap-4 text-sm sm:grid-cols-2 [&_dt]:font-semibold [&_dd]:mt-1 [&_dd]:wrap-anywhere [&_dd]:text-muted">
          <div><dt>Email</dt><dd>{user.email}</dd></div>
          <div><dt>Role</dt><dd>{roleLabel ?? user.role}</dd></div>
          <div><dt>Account ID</dt><dd>{user.userId}</dd></div>
          {user.profileId && <div><dt>Profile ID</dt><dd>{user.profileId}</dd></div>}
          <div><dt>Account created</dt><dd>{new Date(user.createdAt).toLocaleDateString()}</dd></div>
          {user.department && <div><dt>Department</dt><dd>{user.department}</dd></div>}
          {user.staffRole && <div><dt>Staff role</dt><dd>{staffRoles.find((role) => role.value === user.staffRole)?.label ?? user.staffRole}</dd></div>}
          {details.data?.dateOfBirth && <div><dt>Date of birth</dt><dd>{details.data.dateOfBirth}</dd></div>}
          {details.data?.phoneNumber && <div><dt>Phone number</dt><dd>{details.data.phoneNumber}</dd></div>}
        </dl>
      </div>}
    </section>
  )
}
