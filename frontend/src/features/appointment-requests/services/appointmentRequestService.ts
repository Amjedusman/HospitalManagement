import { useSyncExternalStore } from 'react'
import { useAuth } from '@/features/auth/hooks/useAuth'
import { accessTokenStore } from '@/features/auth/services/accessTokenStore'
import { apiClient, type AccountScopedRequestConfig } from '@/services/api/apiClient'
import { API_ENDPOINTS } from '@/services/api/apiEndpoints'

export const appointmentRequestsPath = '/patient/appointment-requests'

export const visitTypes = {
  Consultation: 'Consultation',
  FollowUp: 'Follow-up',
  Lab: 'Lab',
  Immunization: 'Immunization',
  Procedure: 'Procedure',
} as const

export const preferredTimes = ['Any', 'Morning', 'Afternoon', 'Evening'] as const

export const pregnancyStatuses = {
  Pregnant: 'Pregnant',
  NotPregnant: 'Not pregnant',
  Unsure: 'Unsure',
  PreferNotToSay: 'Prefer not to say',
} as const

export const allergyStatuses = {
  Reported: 'Report allergies',
  NoKnownAllergies: 'No known allergies',
  Unknown: 'Unknown or not sure',
} as const

export type CatalogueCategory = 'ReasonForVisit' | 'Symptoms' | 'MedicalHistory' | 'CurrentMedications' | 'Allergies'
export type PregnancyStatus = keyof typeof pregnancyStatuses
export type AllergyStatus = keyof typeof allergyStatuses

export interface CatalogueChoice {
  id: string
  name: string
}

export interface ClinicalSelection {
  options: CatalogueChoice[]
  otherText: string | null
}

interface CataloguePage {
  items: (CatalogueChoice & { description: string | null })[]
  page: number
  hasMore: boolean
}

export interface AppointmentRequestInput {
  visitDetails: {
    reasonSelection: { option: CatalogueChoice | null; otherText: string | null }
    symptomSelection: ClinicalSelection
    durationInDays: number | null
    symptomOnset: string | null
    visitType: keyof typeof visitTypes | null
  }
  clinicalContext: {
    medicalHistorySelection: ClinicalSelection
    currentMedicationSelection: ClinicalSelection
    allergyReport: ClinicalSelection & { status: AllergyStatus | null }
    pregnancyStatus: PregnancyStatus | null
  }
  appointmentPreferences: {
    earliestDate: string | null
    latestDate: string | null
    preferredTimeOfDay: typeof preferredTimes[number]
    preferredDoctorId: string | null
    preferredFacilityId: string | null
    department: string | null
  }
  triageConsentGranted: boolean
}

export function selectionText(selection: ClinicalSelection) {
  return [...selection.options.map((option) => option.name), selection.otherText].filter(Boolean).join(', ') || 'Not provided'
}

export function allergyText(report: AppointmentRequestInput['clinicalContext']['allergyReport']) {
  if (report.status === 'Reported') return selectionText(report)
  return report.status ? allergyStatuses[report.status] : 'Unanswered'
}

function selectionInput(selection: ClinicalSelection) {
  return { catalogueIds: selection.options.map((option) => option.id), otherText: selection.otherText }
}

function payload(input: AppointmentRequestInput) {
  const { visitDetails, clinicalContext } = input
  return {
    ...input,
    visitDetails: {
      ...visitDetails,
      reasonSelection: {
        catalogueId: visitDetails.reasonSelection.option?.id ?? null,
        otherText: visitDetails.reasonSelection.otherText,
      },
      symptomSelection: selectionInput(visitDetails.symptomSelection),
    },
    clinicalContext: {
      medicalHistorySelection: selectionInput(clinicalContext.medicalHistorySelection),
      currentMedicationSelection: selectionInput(clinicalContext.currentMedicationSelection),
      allergyReport: { status: clinicalContext.allergyReport.status, ...selectionInput(clinicalContext.allergyReport) },
      pregnancyStatus: clinicalContext.pregnancyStatus,
    },
  }
}

export interface AppointmentRequestLifecycle {
  requestId: string
  status: string
  createdAt: string
  updatedAt: string
  submittedAt: string | null
}

export type UrgencyBand = 'Routine' | 'Soon' | 'Urgent' | 'Emergency'
export type PatientStage = 'Submitted' | 'UnderTriage' | 'Pending' | 'AppointmentProposalAvailable' | 'AppointmentConfirmed'
  | 'AppointmentProposalExpired' | 'AnotherSlotRequested' | 'AppointmentCancelled'
export type TriageOutcome = 'Routine' | 'Soon' | 'ReferToClinicalStaff' | 'EmergencyReferral'

export interface AppointmentRequestStatus extends AppointmentRequestLifecycle {
  proposalPending?: boolean
  proposalDiagnostic?: string | null
  triageMessage?: string | null
  triageOutcome?: TriageOutcome | null
  emergencyGuidance?: string | null
  urgencyBand?: UrgencyBand | null
  patientStage?: PatientStage | null
  anotherSlotRequestedAt?: string
  proposal?: PatientProposal
  appointment?: PatientAppointment
}

export interface ProposalSlot {
  facility: string
  doctor: string
  nurse: string | null
  room: string | null
  facilityTimeZone: string | null
  start: string
  end: string
}

export interface PatientProposal {
  slot: ProposalSlot
  status: string
  expiresAt: string
  canAccept: boolean
  canReject: boolean
  canRequestAnotherSlot: boolean
  rejectionReason: string | null
}

export interface PatientAppointment {
  appointmentId: string
  confirmedAt: string | null
  slot: ProposalSlot
  status: 'Scheduled' | 'Confirmed' | 'Completed' | 'Cancelled' | 'NoShow'
  cancelledAt: string | null
  cancellationCutoff: string
  canCancel: boolean
}

interface AppointmentCancellation {
  status: 'Cancelled'
  cancelledAt: string
}

export type ProposalAction = { type: 'accept' | 'request-another-slot' } | { type: 'reject'; reason: string }

interface ProposalResponse {
  requestId: string
  status: string
  anotherSlotRequestedAt: string | null
  rejectionReason: string | null
  appointmentId: string | null
  confirmedAt: string | null
}

export interface AppointmentRequestDetails extends AppointmentRequestInput, AppointmentRequestLifecycle {
  appointmentPreferences: AppointmentRequestInput['appointmentPreferences'] & {
    preferredDoctorName: string | null
    preferredFacilityName: string | null
  }
}

export interface AppointmentRequestSummary extends Omit<AppointmentRequestLifecycle, 'createdAt'> {
  reasonForVisit: string
}

export interface PreferenceOption {
  id: string
  name: string
}

export interface PreferenceOptions {
  facilities: PreferenceOption[]
}

export interface DoctorOption {
  id: string
  firstName: string
  lastName: string
  department: string
}

export function useAppointmentAccountId() {
  const { user } = useAuth()
  const activeAccountId = useSyncExternalStore(accessTokenStore.subscribe, accessTokenStore.getAccountId)
  return user?.userId === activeAccountId ? activeAccountId : null
}

export const appointmentRequestsKey = (accountId: string) => ['appointment-requests', accountId] as const

function config(expectedAccountId: string, signal: AbortSignal): AccountScopedRequestConfig {
  return { expectedAccountId, signal }
}

const endpoints = API_ENDPOINTS.appointmentRequests

export const appointmentRequestService = {
  async list(accountId: string, signal: AbortSignal) {
    const response = await apiClient.get<AppointmentRequestSummary[]>(endpoints.mine, config(accountId, signal))
    return response.data
  },
  async get(accountId: string, requestId: string, signal: AbortSignal) {
    const response = await apiClient.get<AppointmentRequestDetails>(endpoints.detail(requestId), config(accountId, signal))
    return response.data
  },
  async status(accountId: string, requestId: string, signal: AbortSignal) {
    const response = await apiClient.get<AppointmentRequestStatus>(endpoints.status(requestId), config(accountId, signal))
    return response.data
  },
  async cancelAppointment(accountId: string, appointmentId: string) {
    const config: AccountScopedRequestConfig = { expectedAccountId: accountId }
    const response = await apiClient.post<AppointmentCancellation>(API_ENDPOINTS.appointments.cancel(appointmentId), undefined, config)
    return response.data
  },
  async respondToProposal(accountId: string, requestId: string, action: ProposalAction) {
    const response = await apiClient.post<ProposalResponse>(
      endpoints.proposalResponse(requestId, action.type),
      action.type === 'reject' ? { reason: action.reason } : undefined,
      { expectedAccountId: accountId } as AccountScopedRequestConfig,
    )
    return response.data
  },
  async options(accountId: string, signal: AbortSignal) {
    const response = await apiClient.get<PreferenceOptions>(endpoints.options, config(accountId, signal))
    return response.data
  },
  async doctorOptions(accountId: string, facilityId: string, department: string, signal: AbortSignal) {
    return (await apiClient.get<DoctorOption[]>(endpoints.doctorOptions, {
      ...config(accountId, signal), params: { facilityId, department },
    })).data
  },
  async catalogue(accountId: string, category: CatalogueCategory, q: string, page: number, signal: AbortSignal) {
    const response = await apiClient.get<CataloguePage>(endpoints.catalogues, {
      ...config(accountId, signal), params: { category, q, page },
    })
    return response.data
  },
  async saveDraft(accountId: string, requestId: string | undefined, input: AppointmentRequestInput, signal: AbortSignal) {
    const response = requestId
      ? await apiClient.put<AppointmentRequestLifecycle>(endpoints.draft(requestId), payload(input), config(accountId, signal))
      : await apiClient.post<AppointmentRequestLifecycle>(endpoints.drafts, payload(input), config(accountId, signal))
    return response.data
  },
  async submit(accountId: string, requestId: string | undefined, input: AppointmentRequestInput, accuracyConfirmed: boolean, signal: AbortSignal) {
    const response = await apiClient.post<AppointmentRequestLifecycle>(
      requestId ? endpoints.submitDraft(requestId) : endpoints.root,
      { ...payload(input), accuracyConfirmed },
      { ...config(accountId, signal), timeout: 75_000 },
    )
    return response.data
  },
}
