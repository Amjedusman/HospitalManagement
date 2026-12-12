import { apiClient, type AccountScopedRequestConfig } from '@/services/api/apiClient'
import { API_ENDPOINTS } from '@/services/api/apiEndpoints'

export interface ProfileAddress {
  street: string
  city: string
  country: string
  state: string
  postalCode: string
}

export interface ProfileEmergencyContact {
  name: string
  relationship: string
  phoneNumber: string
}

export interface PatientProfile {
  demographics: {
    firstName: string
    lastName: string
    dateOfBirth: string
  }
  contactInformation: {
    email: string
    phoneNumber: string
    address: ProfileAddress | null
  }
  emergencyContact: ProfileEmergencyContact | null
}

export const patientProfileService = {
  async get(accountId: string, signal: AbortSignal): Promise<PatientProfile> {
    const config: AccountScopedRequestConfig = { expectedAccountId: accountId, signal }
    const { data } = await apiClient.get<PatientProfile>(API_ENDPOINTS.patients.me, config)
    return data
  },

  async update(accountId: string, profile: PatientProfile, signal: AbortSignal): Promise<PatientProfile> {
    const config: AccountScopedRequestConfig = { expectedAccountId: accountId, signal }
    const { data } = await apiClient.put<PatientProfile>(API_ENDPOINTS.patients.me, profile, config)
    return data
  },
}
