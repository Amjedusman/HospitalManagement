import { Link } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import { ArrowRight, Building2, UserRoundPlus } from 'lucide-react'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { DirectoryError } from '@/features/user-management/components/DirectoryControls'
import { linkedPanel, pageTitle, primaryLink, sectionTitle, textLink } from '@/components/uiClasses'
import { directoryIcons } from '../directoryIcons'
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
    <section className="grid min-w-0 gap-5">
      <header className="flex flex-wrap items-center justify-between gap-4 border-b border-line pb-5">
        <div className="space-y-1">
          <h1 className={pageTitle}>Administrator dashboard</h1>
          <p className="text-sm text-muted">Manage user accounts and facility resources.</p>
        </div>
        <div className="flex flex-wrap items-center gap-3">
          <Link className={primaryLink} to="/admin/register">
            <UserRoundPlus size={18} aria-hidden="true" /> Register user
          </Link>
          <Link className={textLink + ' inline-flex min-h-11 items-center gap-2 text-sm'} to="/admin/facilities">
            <Building2 size={18} aria-hidden="true" /> Facility management
          </Link>
        </div>
      </header>
      {overview.isPending && <p role="status">Loading user counts…</p>}
      {overview.isError && <DirectoryError retry={() => void overview.refetch()} />}
      <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
        {userCategories.map((category) => {
          const Icon = directoryIcons[category.role]
          const count = overview.data?.counts[category.count]
          return (
            <Link key={category.slug} className={linkedPanel + ' grid content-start gap-3'} to={`/admin/users/${category.slug}`}>
              <div className="flex items-start justify-between gap-2">
                <span className="grid size-10 place-items-center rounded-lg bg-brand-soft text-brand"><Icon size={21} aria-hidden="true" /></span>
                <span className="text-3xl font-semibold tabular-nums">{count ?? '—'}</span>
              </div>
              <h2 className={sectionTitle}>{category.label}</h2>
              <span className="flex items-center gap-2 text-sm font-medium text-brand">
                View all {category.label.toLowerCase()} <ArrowRight size={16} aria-hidden="true" />
              </span>
            </Link>
          )
        })}
      </div>
    </section>
  )
}
