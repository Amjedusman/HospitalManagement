import { ShieldAlert } from 'lucide-react'
import { Link } from 'react-router-dom'
import { panel, pageTitle, primaryLink } from '@/components/uiClasses'

export default function UnauthorizedPage() {
  return (
    <section className={panel + ' mx-auto mt-10 max-w-lg space-y-4 text-center'}>
      <ShieldAlert className="mx-auto text-brand" size={36} aria-hidden="true" />
      <h1 className={pageTitle}>Access denied</h1>
      <p className="text-muted">You don’t have permission to access this page.</p>
      <Link to="/" className={primaryLink}>Return home</Link>
    </section>
  )
}
