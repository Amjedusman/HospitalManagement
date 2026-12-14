import { apiClient, type AccountScopedRequestConfig } from '@/services/api/apiClient'
import { API_ENDPOINTS } from '@/services/api/apiEndpoints'

interface FacilityOption { id: string; name: string; city?: string | null; country?: string | null }
interface FacilityDetails extends FacilityOption { city: string | null; country: string | null; timeZoneId: string | null }
interface Clinician { id: string; firstName: string; lastName: string; department?: string }
interface Room { id: string; name: string; roomType: string | number; capacity: number; isActive: boolean }
interface SeedResult {
  firstDate: string; lastDate: string; doctorsProcessed: number; nursesProcessed: number; roomsProcessed: number
  slotsCreated: number; slotsSkipped: number
}

const endpoint = API_ENDPOINTS.administrators.facilities
const path = (id: string) => endpoint + '/' + encodeURIComponent(id)

export const facilityManagementService = {
  async list(expectedAccountId: string, signal: AbortSignal) {
    return (await apiClient.get<FacilityOption[]>(endpoint, { expectedAccountId, signal } as AccountScopedRequestConfig)).data
  },
  async detail(id: string, expectedAccountId: string, signal: AbortSignal) {
    return (await apiClient.get<FacilityDetails>(path(id), { expectedAccountId, signal } as AccountScopedRequestConfig)).data
  },
  async clinicians(id: string, type: 'doctors' | 'nurses', expectedAccountId: string, signal: AbortSignal) {
    return (await apiClient.get<Clinician[]>(path(id) + '/' + type, { expectedAccountId, signal } as AccountScopedRequestConfig)).data
  },
  async rooms(id: string, expectedAccountId: string, signal: AbortSignal) {
    return (await apiClient.get<Room[]>(path(id) + '/rooms', { expectedAccountId, signal } as AccountScopedRequestConfig)).data
  },
  async seed(id: string, expectedAccountId: string) {
    const config: AccountScopedRequestConfig = { expectedAccountId, replayAfterRefresh: false }
    return (await apiClient.post<SeedResult>(path(id) + '/availability/seed', undefined, config)).data
  },
}
