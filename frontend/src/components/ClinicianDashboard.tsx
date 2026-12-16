import { UserRound } from 'lucide-react'
import type { LucideIcon } from 'lucide-react'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { pageTitle, panel, sectionTitle } from './uiClasses'

export default function ClinicianDashboard({ title, description, icon: Icon }: {
  title: string
  description: string
  icon: LucideIcon
}) {
  const { user } = useAuth()

  return (
    <section className="grid max-w-4xl gap-5">
      <header className="flex items-start gap-4 rounded-2xl bg-sidebar p-5 text-white sm:p-8">
        <span className="grid size-12 shrink-0 place-items-center rounded-xl bg-white/10">
          <Icon size={24} aria-hidden="true" />
        </span>
        <div className="space-y-2">
          <h1 className={pageTitle + ' text-white'}>{title}</h1>
          <p className="text-sm text-teal-50/85">{description}</p>
        </div>
      </header>
      <section className={panel + ' space-y-2'}>
        <h2 className={sectionTitle + ' flex items-center gap-2'}>
          <UserRound size={19} className="text-brand" aria-hidden="true" /> Signed-in account
        </h2>
        <p className="wrap-anywhere text-sm text-muted">{user?.email}</p>
      </section>
    </section>
  )
}
