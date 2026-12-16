import { Outlet } from 'react-router-dom'
import { CalendarDays, ShieldCheck } from 'lucide-react'
import HealixBrand from '@/components/HealixBrand'

export default function AuthLayout() {
  return (
    <main className="mx-auto grid min-h-dvh max-w-7xl items-center gap-6 p-4 sm:p-8 lg:grid-cols-2 lg:gap-12">
      <aside className="hidden min-h-[36rem] flex-col justify-between rounded-3xl bg-sidebar p-10 text-white lg:flex xl:p-14">
        <HealixBrand />
        <div className="max-w-md space-y-6">
          <h2 className="text-4xl font-semibold tracking-tight">Your healthcare portal</h2>
          <ul className="space-y-5 text-sm text-teal-50/85">
            <li className="flex items-center gap-3"><CalendarDays size={20} aria-hidden="true" /> Request and manage appointments</li>
            <li className="flex items-center gap-3"><ShieldCheck size={20} aria-hidden="true" /> Sign in with your patient or workforce account</li>
          </ul>
        </div>
      </aside>
      <div className="mx-auto w-full max-w-md">
        <div className="mb-6 lg:hidden"><HealixBrand /></div>
        <Outlet />
      </div>
    </main>
  )
}
