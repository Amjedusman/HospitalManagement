import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useAuth } from '@/features/auth/hooks/useAuth'
import RegistrationForm from '@/features/user-management/components/RegistrationForm'
import { field, pageTitle, panel, textLink } from '@/components/uiClasses'
import { userCategories } from '../userCategories'

const registrationOptions = [
  { role: userCategories[0].role, label: 'Patient' },
  { role: userCategories[1].role, label: 'Doctor' },
  { role: userCategories[2].role, label: 'Nurse' },
  { role: userCategories[3].role, label: 'Staff member' },
  { role: userCategories[4].role, label: 'Administrator' },
] as const

export default function AdministratorRegistrationPage() {
  const accountId = useAuth().user?.userId
  const [selected, setSelected] = useState<string>('')
  const option = registrationOptions.find(({ role }) => role === selected)
  return (
    <section className="grid min-w-0 gap-5">
      <Link className={textLink + ' w-fit text-sm'} to="/admin/dashboard">Back to Administrator dashboard</Link>
      <h1 className={pageTitle}>Register user</h1>
      <div className={panel + ' space-y-3'}>
        <label className="grid max-w-sm gap-2 text-sm font-semibold">User type
          <select className={field} value={selected} onChange={(event) => setSelected(event.target.value)}>
            <option value="">Select a user type</option>
            {registrationOptions.map(({ role, label }) => <option value={role} key={role}>{label}</option>)}
          </select>
        </label>
        {accountId && option && <RegistrationForm key={accountId + option.role} accountId={accountId}
          role={option.role} label={option.label} />}
      </div>
    </section>
  )
}
