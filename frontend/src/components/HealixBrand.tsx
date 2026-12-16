import { HeartPulse } from 'lucide-react'
import { Link } from 'react-router-dom'

export default function HealixBrand({ compact = false }: { compact?: boolean }) {
  return (
    <Link to="/" className="inline-flex w-fit items-center gap-2.5 rounded-lg font-semibold tracking-tight">
      <span className="grid size-10 shrink-0 place-items-center rounded-xl bg-brand text-white">
        <HeartPulse size={23} aria-hidden="true" />
      </span>
      <span className={compact ? 'sr-only' : 'text-xl'}>Healix</span>
    </Link>
  )
}
