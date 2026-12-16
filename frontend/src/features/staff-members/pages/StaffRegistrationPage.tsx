import { Link } from 'react-router-dom'
import { useAuth } from '@/features/auth/hooks/useAuth'
import RegistrationForm from '@/features/user-management/components/RegistrationForm'
import { pageTitle, panel, textLink } from '@/components/uiClasses'

export default function StaffRegistrationPage() {
  const accountId = useAuth().user?.userId
  return (
    <section className="grid min-w-0 gap-5">
      <Link className={textLink + ' w-fit text-sm'} to="/staff/dashboard">Back to staff dashboard</Link>
      <h1 className={pageTitle}>Register patient</h1>
      <div className={panel + ' space-y-3'}>
        {accountId && <RegistrationForm key={accountId} accountId={accountId} role="Patient" label="Patient" />}
      </div>
    </section>
  )
}
