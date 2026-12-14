import { useRef } from 'react'
import { useQuery } from '@tanstack/react-query'
import { accessTokenStore } from '@/features/auth/services/accessTokenStore'
import type { ApiError } from '@/services/api/apiClient'
import { appointmentRequestService, appointmentRequestsKey, type AppointmentRequestStatus } from '../services/appointmentRequestService'
import { statusPollDelay } from './statusPolling'

export const appointmentRequestStatusKey = (accountId: string, requestId: string) =>
  [...appointmentRequestsKey(accountId), 'status', requestId] as const

export function useAppointmentRequestStatus(accountId: string, requestId: string, enabled: boolean) {
  const budget = useRef({ key: '', start: 0, initialCount: 0, successCount: 0, errorsAtSuccess: 0 })
  return useQuery<AppointmentRequestStatus, ApiError>({
    queryKey: appointmentRequestStatusKey(accountId, requestId),
    queryFn: ({ signal }) => appointmentRequestService.status(accountId, requestId, signal),
    enabled: enabled && accessTokenStore.getAccountId() === accountId,
    gcTime: 0,
    retry: false,
    refetchIntervalInBackground: false,
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
    refetchInterval: ({ state }) => {
      if (!enabled || accessTokenStore.getAccountId() !== accountId || !state.data) return false
      const key = accountId + ':' + requestId
      const count = state.dataUpdateCount + state.errorUpdateCount
      if (budget.current.key !== key) {
        budget.current = {
          key, start: Date.now(), initialCount: count,
          successCount: state.dataUpdateCount, errorsAtSuccess: state.errorUpdateCount,
        }
      }
      if (budget.current.successCount !== state.dataUpdateCount) {
        budget.current.successCount = state.dataUpdateCount
        budget.current.errorsAtSuccess = state.errorUpdateCount
      }
      return statusPollDelay(state.data, Date.now() - budget.current.start,
        count - budget.current.initialCount, state.errorUpdateCount - budget.current.errorsAtSuccess)
    },
  })
}
