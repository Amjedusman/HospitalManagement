import { useQuery } from '@tanstack/react-query'
import type { ApiError } from '@/services/api/apiClient'
import {
  appointmentRequestService, appointmentRequestsKey, type AppointmentRequestSummary,
} from '../services/appointmentRequestService'

export function useAppointmentRequestHistory(accountId: string) {
  return useQuery<AppointmentRequestSummary[], ApiError>({
    queryKey: [...appointmentRequestsKey(accountId), 'list'],
    queryFn: ({ signal }) => appointmentRequestService.list(accountId, signal),
    gcTime: 0,
    retry: false,
  })
}
