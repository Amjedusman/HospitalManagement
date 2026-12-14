import { apiClient, type AccountScopedRequestConfig } from '@/services/api/apiClient'
import { API_ENDPOINTS } from '@/services/api/apiEndpoints'
import type { DirectoryRole } from '../userCategories'

export interface UserDirectoryItem {
  userId: string
  profileId: string | null
  firstName: string | null
  lastName: string | null
  email: string
  role: DirectoryRole
  createdAt: string
  department: string | null
  staffRole: string | null
}

export interface UserDirectoryPage {
  items: UserDirectoryItem[]
  page: number
  hasMore: boolean
  counts: {
    patients: number
    doctors: number
    nurses: number
    staffMembers: number
    administrators: number
    total: number
  }
}

interface UserDirectoryDetails {
  user: UserDirectoryItem
  dateOfBirth: string | null
  phoneNumber: string | null
}

export const userDirectoryKey = (accountId: string) => ['administrator-users', accountId] as const

export const userDirectoryService = {
  async list(accountId: string, role: DirectoryRole | undefined, search: string, page: number, signal: AbortSignal) {
    const config: AccountScopedRequestConfig = { expectedAccountId: accountId, signal, params: { role, search, page } }
    return (await apiClient.get<UserDirectoryPage>(API_ENDPOINTS.administrators.users, config)).data
  },
  async details(accountId: string, userId: string, signal: AbortSignal) {
    const config: AccountScopedRequestConfig = { expectedAccountId: accountId, signal }
    return (await apiClient.get<UserDirectoryDetails>(API_ENDPOINTS.administrators.user(userId), config)).data
  },
}
