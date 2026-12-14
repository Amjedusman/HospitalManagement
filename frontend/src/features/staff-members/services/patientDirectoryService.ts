import { apiClient, type AccountScopedRequestConfig } from '@/services/api/apiClient'
import { API_ENDPOINTS } from '@/services/api/apiEndpoints'

interface PatientDirectoryPage {
  items: { patientId: string; firstName: string; lastName: string; email: string; registeredAt: string }[]
  page: number
  hasMore: boolean
  totalCount: number
}

export const patientDirectoryKey = (accountId: string) => ['staff-patients', accountId] as const

export async function listPatients(accountId: string, search: string, page: number, signal: AbortSignal) {
  const config: AccountScopedRequestConfig = { expectedAccountId: accountId, signal, params: { search, page } }
  return (await apiClient.get<PatientDirectoryPage>(API_ENDPOINTS.patients.list, config)).data
}
