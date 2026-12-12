import { useQuery } from '@tanstack/react-query'
import { accessTokenStore } from '@/features/auth/services/accessTokenStore'
import type { ApiError } from '@/services/api/apiClient'
import {
  appointmentRequestService, appointmentRequestsKey, type AppointmentRequestStatus,
} from '../services/appointmentRequestService'

const pollingIntervalMs = 8_000

export const appointmentRequestStatusKey = (accountId: string, requestId: string) =>
  [...appointmentRequestsKey(accountId), 'status', requestId] as const

export function useAppointmentRequestStatus(accountId: string, requestId: string, enabled: boolean) {
  return useQuery<AppointmentRequestStatus, ApiError>({
    queryKey: appointmentRequestStatusKey(accountId, requestId),
    queryFn: ({ signal }) => appointmentRequestService.status(accountId, requestId, signal),
    enabled: enabled && accessTokenStore.getAccountId() === accountId,
    gcTime: 0,
    retry: false,
    refetchIntervalInBackground: false,
    refetchInterval: ({ state }) => {
      if (!enabled || state.status !== 'success' || !state.data || accessTokenStore.getAccountId() !== accountId) return false

      const { status, patientStage } = state.data
      return status === 'Submitted' || status === 'UnderValidation' ||
        (status === 'AwaitingTriage' && patientStage === 'UnderTriage')
        ? pollingIntervalMs
        : false
    },
  })
}
