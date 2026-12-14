import { apiClient, type AccountScopedRequestConfig } from '@/services/api/apiClient'
import { API_ENDPOINTS } from '@/services/api/apiEndpoints'
import type { staffRoles } from '@/features/administrators/userCategories'

type Account = { email: string; password: string }
type Name = { firstName: string; lastName: string }
type StaffRole = (typeof staffRoles)[number]['value']

export interface PatientRegistration {
  account: Account
  demographics: Name & { dateOfBirth: string }
  contactInformation: {
    phoneNumber: string
    address?: { street: string; city: string; state: string; postalCode: string; country: string }
  }
  emergencyContact?: { name: string; relationship: string; phoneNumber: string }
}

export type Registration =
  | { kind: 'Patient'; input: PatientRegistration }
  | { kind: 'Doctor'; input: { account: Account; doctor: Name & { department: string; facilityIds: string[] } } }
  | { kind: 'Nurse'; input: { account: Account; nurse: Name & { facilityIds: string[] } } }
  | { kind: 'StaffMember'; input: { account: Account; staffMember: Name & { staffRole: StaffRole } } }
  | { kind: 'Administrator'; input: { account: Account; administrator: Name } }

export async function registerUser(accountId: string, registration: Registration) {
  const config: AccountScopedRequestConfig = { expectedAccountId: accountId, replayAfterRefresh: false }
  switch (registration.kind) {
    case 'Patient':
      await apiClient.post(API_ENDPOINTS.patients.register, registration.input, config)
      break
    case 'Doctor':
      await apiClient.post(API_ENDPOINTS.doctors.register, registration.input, config)
      break
    case 'Nurse':
      await apiClient.post(API_ENDPOINTS.nurses.register, registration.input, config)
      break
    case 'StaffMember':
      await apiClient.post(API_ENDPOINTS.staffMembers.register, registration.input, config)
      break
    case 'Administrator':
      await apiClient.post(API_ENDPOINTS.administrators.register, registration.input, config)
      break
  }
}

export async function listRegistrationFacilities(accountId: string, signal: AbortSignal) {
  const config: AccountScopedRequestConfig = { expectedAccountId: accountId, signal }
  return (await apiClient.get<{ id: string; name: string }[]>(API_ENDPOINTS.administrators.facilities, config)).data
}
