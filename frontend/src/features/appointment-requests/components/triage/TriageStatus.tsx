import type { AppointmentRequestStatus } from '../../services/appointmentRequestService'
import { Activity, TriangleAlert } from 'lucide-react'
import { sectionTitle } from '@/components/uiClasses'
import { triagePresentation } from './triagePresentation'

export default function TriageStatus({ current }: { current: AppointmentRequestStatus }) {
  const presentation = triagePresentation(current)

  if (presentation.emergency) {
    return (
      <div className="space-y-2 rounded-lg border border-red-200 border-l-4 border-l-red-700 bg-red-50 p-4 text-red-950" role="alert">
        <h3 className="flex items-center gap-2 text-lg font-semibold">
          <TriangleAlert size={21} className="shrink-0" aria-hidden="true" /> {presentation.title}
        </h3>
        <p>{presentation.message}</p>
        <p className="font-semibold whitespace-pre-line">
          {presentation.guidance}
        </p>
        {presentation.additionalGuidance && <p>{presentation.additionalGuidance}</p>}
      </div>
    )
  }

  return (
    <div className="space-y-1 rounded-lg bg-brand-soft p-3" role="status" aria-atomic="true">
      <h3 className={sectionTitle + ' flex items-center gap-2'}>
        <Activity size={19} className="shrink-0 text-brand" aria-hidden="true" /> {presentation.title}
      </h3>
      {presentation.message && <p className="text-sm text-muted">{presentation.message}</p>}
    </div>
  )
}
