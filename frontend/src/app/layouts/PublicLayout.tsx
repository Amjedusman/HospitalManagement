import { Link, Outlet } from 'react-router-dom'
import HealixBrand from '@/components/HealixBrand'
import { primaryLink, textLink } from '@/components/uiClasses'

export default function PublicLayout() {
  return (
    <div className="min-h-dvh">
      <header className="border-b border-line bg-white">
        <div className="mx-auto flex min-h-18 max-w-7xl items-center justify-between gap-3 px-4 sm:px-8">
          <HealixBrand />
          <nav aria-label="Public navigation" className="flex items-center gap-4 sm:gap-7">
            <Link to="/" className={textLink + ' hidden text-sm sm:inline'}>Home</Link>
            <Link to="/login" className={primaryLink}>Sign in</Link>
          </nav>
        </div>
      </header>
      <main><Outlet /></main>
    </div>
  )
}
