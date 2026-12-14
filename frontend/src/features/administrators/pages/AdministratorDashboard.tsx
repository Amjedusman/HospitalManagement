import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { DirectoryError } from '@/features/user-management/components/DirectoryControls'
import styles from '@/features/user-management/UserManagement.module.scss'
import { userCategories } from '../userCategories'
import { userDirectoryKey, userDirectoryService } from '../services/userDirectoryService'

export default function AdministratorDashboard() {
  const accountId = useAuth().user?.userId ?? ''
  const overview = useQuery({
    queryKey: [...userDirectoryKey(accountId), 'overview'],
    queryFn: ({ signal }) => userDirectoryService.list(accountId, undefined, '', 1, signal),
    enabled: !!accountId,
  })
  return (
    <section className={styles.page}>
      <header className={styles.header}>
        <h1>Administrator dashboard</h1>
        <Link className={styles.primary} to="/admin/register">Register user</Link>
        <Link className={styles.secondary} to="/admin/facilities">Facility management</Link>
      </header>
      {overview.isPending && <p role="status">Loading user counts…</p>}
      {overview.isError && <DirectoryError retry={() => void overview.refetch()} />}
      <div className={styles.cards}>
        {userCategories.map((category) => (
          <Link key={category.slug} className={styles.categoryCard} to={`/admin/users/${category.slug}`}>
            <h2>{category.label}</h2>
            <strong className={styles.count}>{overview.data?.counts[category.count] ?? '—'}</strong>
            <span>View all {category.label.toLowerCase()}</span>
          </Link>
        ))}
      </div>
    </section>
  )
}
