import { useEffect, useRef, useState } from 'react'
import {
  Building2, CalendarDays, CalendarPlus, ChevronDown, ChevronRight, LayoutDashboard,
  LogOut, Menu, PanelLeftClose, PanelLeftOpen, UserRound, UserRoundPlus, UsersRound, X,
} from 'lucide-react'
import type { LucideIcon } from 'lucide-react'
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import HealixBrand from '@/components/HealixBrand'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { getDashboardPath } from '@/features/auth/utils/getDashboardPath'
import { userCategories } from '@/features/administrators/userCategories'
import { directoryIcons } from '@/features/administrators/directoryIcons'
import { appointmentRequestsPath } from '@/features/appointment-requests/services/appointmentRequestService'

interface NavigationItem {
  label: string
  to: string
  icon: LucideIcon
  end?: boolean
}

function roleNavigation(role: string): NavigationItem[] {
  if (role === 'Patient') {
    return [
      { label: 'Appointment requests', to: appointmentRequestsPath, icon: CalendarDays },
      { label: 'New request', to: appointmentRequestsPath + '/new', icon: CalendarPlus },
      { label: 'My profile', to: '/patient/profile', icon: UserRound },
    ]
  }
  if (role === 'Administrator') {
    return [
      ...userCategories.map((category) => ({
        label: category.label,
        to: '/admin/users/' + category.slug,
        icon: directoryIcons[category.role],
      })),
      { label: 'Register user', to: '/admin/register', icon: UserRoundPlus },
      { label: 'Facility management', to: '/admin/facilities', icon: Building2 },
    ]
  }
  if (role === 'StaffMember') {
    return [
      { label: 'All patients', to: '/staff/patients', icon: UsersRound, end: true },
      { label: 'Register patient', to: '/staff/patients/register', icon: UserRoundPlus },
    ]
  }
  return []
}

function DashboardNavigation({ items, compact, pathname, onNavigate }: {
  items: NavigationItem[]
  compact?: boolean
  pathname: string
  onNavigate?: () => void
}) {
  return (
    <nav aria-label="Workspace navigation" className="grid gap-1">
      {items.map(({ label, to, icon: Icon, end }) => (
        <NavLink
          key={to}
          to={to}
          end={end || (to === appointmentRequestsPath && pathname === appointmentRequestsPath + '/new')}
          onClick={onNavigate}
          title={compact ? label : undefined}
          className={({ isActive }) => {
            const color = isActive ? 'bg-white/15 text-white' : 'text-teal-50/80 hover:bg-white/10 hover:text-white'
            const alignment = compact ? 'justify-center' : 'px-3'
            return `flex min-h-11 items-center gap-3 rounded-lg text-sm font-medium ${alignment} ${color}`
          }}
        >
          <Icon size={19} className="shrink-0" aria-hidden="true" />
          <span className={compact ? 'sr-only' : ''}>{label}</span>
        </NavLink>
      ))}
    </nav>
  )
}

const iconButton = 'size-11 shrink-0 place-items-center rounded-lg hover:bg-brand-soft'

export default function DashboardLayout() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const { pathname } = useLocation()
  const [compact, setCompact] = useState(false)
  const drawer = useRef<HTMLDialogElement>(null)
  const accountMenu = useRef<HTMLDetailsElement>(null)
  const role = user?.role ?? ''
  const roleLabel = role === 'StaffMember' ? 'Staff member' : role
  const dashboardPath = getDashboardPath(role)
  const links = roleNavigation(role)
  const navigation = [{ label: 'Dashboard', to: dashboardPath, icon: LayoutDashboard, end: true }, ...links]
  const section = [...links].reverse().find(({ to }) => pathname === to || pathname.startsWith(to + '/'))

  useEffect(() => {
    drawer.current?.close()
    accountMenu.current?.removeAttribute('open')
  }, [pathname])

  useEffect(() => {
    const desktop = window.matchMedia('(min-width: 64rem)')
    function closeDrawerOnDesktop() {
      if (desktop.matches) drawer.current?.close()
    }
    desktop.addEventListener('change', closeDrawerOnDesktop)
    return () => desktop.removeEventListener('change', closeDrawerOnDesktop)
  }, [])

  async function handleLogout() {
    try {
      await logout()
    } finally {
      navigate('/login', { replace: true })
    }
  }

  return (
    <div className="flex min-h-dvh">
      <a href="#main-content" className="sr-only focus:not-sr-only focus:fixed focus:top-2 focus:left-2 focus:z-50 focus:bg-white focus:p-3">
        Skip to content
      </a>
      <aside className={`sticky top-0 hidden h-dvh shrink-0 flex-col overflow-y-auto bg-sidebar px-3 py-5 text-white lg:flex ${compact ? 'w-20' : 'w-64'}`}>
        <div className={compact ? 'mb-7 self-center' : 'mb-7 px-2'}>
          <HealixBrand compact={compact} />
        </div>
        <DashboardNavigation items={navigation} compact={compact} pathname={pathname} />
      </aside>

      <dialog ref={drawer} id="mobile-navigation" aria-label="Workspace navigation"
        className="m-0 h-dvh max-h-dvh w-72 max-w-[calc(100%-2rem)] overflow-y-auto bg-sidebar p-4 text-white backdrop:bg-ink/55">
        <div className="mb-6 flex items-center justify-between gap-3">
          <HealixBrand />
          <button type="button" className="grid size-11 place-items-center rounded-lg hover:bg-white/10"
            aria-label="Close navigation" onClick={() => drawer.current?.close()}>
            <X size={21} aria-hidden="true" />
          </button>
        </div>
        <DashboardNavigation items={navigation} pathname={pathname} onNavigate={() => drawer.current?.close()} />
      </dialog>

      <div className="min-w-0 flex-1">
        <header className="sticky top-0 z-10 flex min-h-16 items-center justify-between gap-2 border-b border-line bg-white px-3 sm:px-6">
          <div className="flex min-w-0 items-center gap-2">
            <button type="button" className={iconButton + ' grid lg:hidden'} aria-label="Open navigation"
              aria-haspopup="dialog" aria-controls="mobile-navigation" onClick={() => drawer.current?.showModal()}>
              <Menu size={22} aria-hidden="true" />
            </button>
            <button type="button" className={iconButton + ' hidden lg:grid'}
              aria-label={compact ? 'Expand sidebar' : 'Collapse sidebar'}
              onClick={() => setCompact(!compact)}>
              {compact ? <PanelLeftOpen size={20} aria-hidden="true" /> : <PanelLeftClose size={20} aria-hidden="true" />}
            </button>
            <nav aria-label="Breadcrumb" className="flex min-w-0 items-center gap-2 text-sm text-muted">
              {section ? <>
                <Link to={dashboardPath} className="hidden hover:text-brand sm:inline">Dashboard</Link>
                <ChevronRight size={15} className="hidden shrink-0 sm:block" aria-hidden="true" />
                {pathname === section.to
                  ? <span className="truncate font-semibold text-ink" aria-current="page">{section.label}</span>
                  : <Link to={section.to} className="truncate font-semibold text-ink hover:text-brand">{section.label}</Link>}
              </> : <span aria-current="page" className="truncate font-semibold text-ink">Dashboard</span>}
            </nav>
          </div>

          <details ref={accountMenu} className="relative shrink-0"
            onKeyDown={(event) => {
              if (event.key === 'Escape' && event.currentTarget.open) {
                event.currentTarget.open = false
                event.currentTarget.querySelector('summary')?.focus()
              }
            }}>
            <summary className="flex min-h-11 cursor-pointer list-none items-center gap-2 rounded-lg px-1.5 hover:bg-brand-soft [&::-webkit-details-marker]:hidden">
              <span className="grid size-8 place-items-center rounded-full bg-brand-soft text-brand">
                <UserRound size={17} aria-hidden="true" />
              </span>
              <span className="hidden text-sm font-medium sm:inline">{roleLabel}</span>
              <span className="sr-only">Account</span>
              <ChevronDown size={15} aria-hidden="true" />
            </summary>
            <div className="absolute right-0 mt-2 w-60 max-w-[calc(100vw-2rem)] rounded-xl border border-line bg-white p-2 shadow-md">
              <p className="wrap-anywhere px-2 py-2 text-sm text-muted">{user?.email}</p>
              {role === 'Patient' && <Link to="/patient/profile" onClick={() => accountMenu.current?.removeAttribute('open')}
                className="flex min-h-11 items-center gap-2 rounded-lg px-2 text-sm font-medium hover:bg-brand-soft">
                <UserRound size={17} aria-hidden="true" /> My profile
              </Link>}
              <button type="button" onClick={handleLogout}
                className="flex min-h-11 w-full items-center gap-2 rounded-lg px-2 text-left text-sm font-medium hover:bg-brand-soft">
                <LogOut size={17} aria-hidden="true" /> Sign out
              </button>
            </div>
          </details>
        </header>

        <main id="main-content" tabIndex={-1} className="mx-auto w-full max-w-7xl p-4 outline-none sm:p-6 lg:p-8">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
