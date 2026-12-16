import { ArrowRight, CalendarDays, ClipboardCheck, UserRound } from 'lucide-react'
import { Link, Navigate } from 'react-router-dom'
import { panel, primaryLink } from '@/components/uiClasses'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { getDashboardPath } from '@/features/auth/utils/getDashboardPath'

export default function HomePage() {
  const { isLoading, isAuthenticated, user } = useAuth()

  if (isLoading) {
    return <p className="mx-auto max-w-7xl p-8 text-muted" role="status">Restoring your session…</p>
  }
  if (isAuthenticated) {
    return <Navigate to={user ? getDashboardPath(user.role) : '/unauthorized'} replace />
  }

  return (
    <section className="mx-auto grid max-w-7xl items-center gap-8 px-4 py-12 sm:px-8 lg:grid-cols-[1.1fr_1fr] lg:gap-14 lg:py-24">
      <div className="space-y-5">
        <h1 className="max-w-xl text-4xl leading-tight font-semibold tracking-tight sm:text-6xl">Welcome to Healix</h1>
        <p className="max-w-lg text-lg leading-relaxed text-muted">
          Sign in to request an appointment, check your request status, or open your healthcare team workspace.
        </p>
        <Link to="/login" className={primaryLink}>Sign in <ArrowRight size={18} aria-hidden="true" /></Link>
      </div>
      <ul className={panel + ' divide-y divide-line'}>
        <li className="flex items-start gap-4 py-4">
          <CalendarDays className="shrink-0 text-brand" aria-hidden="true" />
          <div><h2 className="font-semibold">Request an appointment</h2><p className="mt-1 text-sm text-muted">Choose a facility and department, then tell us about your visit.</p></div>
        </li>
        <li className="flex items-start gap-4 py-4">
          <ClipboardCheck className="shrink-0 text-brand" aria-hidden="true" />
          <div><h2 className="font-semibold">Track your request</h2><p className="mt-1 text-sm text-muted">See the latest status and respond when a slot is offered.</p></div>
        </li>
        <li className="flex items-start gap-4 py-4">
          <UserRound className="shrink-0 text-brand" aria-hidden="true" />
          <div><h2 className="font-semibold">Manage your profile</h2><p className="mt-1 text-sm text-muted">Review and update your patient contact information.</p></div>
        </li>
      </ul>
    </section>
  )
}
