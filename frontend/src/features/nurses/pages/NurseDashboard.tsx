import { HeartPulse } from 'lucide-react'
import ClinicianDashboard from '@/components/ClinicianDashboard'

export default function NurseDashboard() {
  return <ClinicianDashboard title="Nurse dashboard" icon={HeartPulse}
    description="You’re signed in to Healix with your nursing account." />
}
