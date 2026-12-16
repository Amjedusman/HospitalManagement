import { Link } from 'react-router-dom'
import { UserRoundPlus, UsersRound } from 'lucide-react'
import { linkedPanel, pageTitle, sectionTitle } from '@/components/uiClasses'

export default function StaffDashboard() {
  return (
    <section className="grid min-w-0 gap-5">
      <header className="space-y-2 rounded-xl border border-line bg-brand-soft p-5 sm:p-8">
        <h1 className={pageTitle}>Staff dashboard</h1>
        <p className="text-sm text-muted">Find registered patients or create a patient account.</p>
      </header>
      <div className="grid gap-4 sm:grid-cols-2">
        <Link className={linkedPanel + ' grid content-start gap-2'} to="/staff/patients">
          <UsersRound size={23} className="text-brand" aria-hidden="true" />
          <h2 className={sectionTitle}>All patients</h2>
          <p className="text-sm text-muted">Search the patient directory.</p>
        </Link>
        <Link className={linkedPanel + ' grid content-start gap-2'} to="/staff/patients/register">
          <UserRoundPlus size={23} className="text-brand" aria-hidden="true" />
          <h2 className={sectionTitle}>Register patient</h2>
          <p className="text-sm text-muted">Create a patient account and profile.</p>
        </Link>
      </div>
    </section>
  )
}
