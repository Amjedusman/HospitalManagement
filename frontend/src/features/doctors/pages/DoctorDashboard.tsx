import { Stethoscope } from 'lucide-react'
import ClinicianDashboard from '@/components/ClinicianDashboard'

export default function DoctorDashboard() {
  return <ClinicianDashboard title="Doctor dashboard" icon={Stethoscope}
    description="You’re signed in to Healix with your doctor account." />
}
