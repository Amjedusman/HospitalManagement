import { useSyncExternalStore } from 'react'
import { Stethoscope } from 'lucide-react'
import ClinicianDashboard from '@/components/ClinicianDashboard'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { accessTokenStore } from '@/features/auth/services/accessTokenStore'
import UpcomingAppointments from '../components/UpcomingAppointments'

export default function DoctorDashboard() {
  const { user } = useAuth()
  const accountId = useSyncExternalStore(accessTokenStore.subscribe, accessTokenStore.getAccountId)

  return (
    <div className="grid max-w-4xl gap-5">
      <ClinicianDashboard title="Doctor dashboard" icon={Stethoscope}
        description="You’re signed in to Healix with your doctor account." />
      {accountId && user?.userId === accountId && <UpcomingAppointments key={accountId} accountId={accountId} />}
    </div>
  )
}
