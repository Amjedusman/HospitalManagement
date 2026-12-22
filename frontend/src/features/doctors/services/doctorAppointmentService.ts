import { apiClient, type AccountScopedRequestConfig } from '@/services/api/apiClient'
import { API_ENDPOINTS } from '@/services/api/apiEndpoints'

export interface DoctorAppointment {
  appointmentId: string
  patientName: string
  visitType: string | null
  start: string
  end: string
  facility: string
  room: string | null
  facilityTimeZone: string | null
}

interface DoctorAppointmentPage {
  items: DoctorAppointment[]
  page: number
  hasMore: boolean
}

export async function listUpcomingAppointments(accountId: string, page: number, signal: AbortSignal) {
  const config: AccountScopedRequestConfig = { expectedAccountId: accountId, params: { page }, signal }
  return (await apiClient.get<DoctorAppointmentPage>(API_ENDPOINTS.doctors.upcomingAppointments, config)).data
}
