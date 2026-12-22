
const API_PREFIX = '/api'
const APPOINTMENT_REQUESTS = `${API_PREFIX}/appointment-requests`

export const API_ENDPOINTS = {
  auth: {
    login: `${API_PREFIX}/auth/login`,
    refresh: `${API_PREFIX}/auth/refresh`,
    logout: `${API_PREFIX}/auth/logout`,
    me: `${API_PREFIX}/auth/me`,
  },

  patients: {
    list: `${API_PREFIX}/patients`,
    register: `${API_PREFIX}/patients`,
    me: `${API_PREFIX}/patients/me`,
  },

  appointments: {
    cancel: (id: string) => `${API_PREFIX}/appointments/${encodeURIComponent(id)}/cancel`,
  },

  appointmentRequests: {
    root: APPOINTMENT_REQUESTS,
    drafts: `${APPOINTMENT_REQUESTS}/drafts`,
    mine: `${APPOINTMENT_REQUESTS}/me`,
    options: `${APPOINTMENT_REQUESTS}/options`,
    doctorOptions: `${APPOINTMENT_REQUESTS}/options/doctors`,
    catalogues: `${APPOINTMENT_REQUESTS}/catalogues`,
    detail: (id: string) => `${APPOINTMENT_REQUESTS}/${encodeURIComponent(id)}`,
    status: (id: string) => `${APPOINTMENT_REQUESTS}/${encodeURIComponent(id)}/status`,
    proposalResponse: (id: string, action: 'accept' | 'reject' | 'request-another-slot') =>
      `${APPOINTMENT_REQUESTS}/${encodeURIComponent(id)}/proposal/${action}`,
    draft: (id: string) => `${APPOINTMENT_REQUESTS}/${encodeURIComponent(id)}/draft`,
    submitDraft: (id: string) => `${APPOINTMENT_REQUESTS}/${encodeURIComponent(id)}/submit`,
  },

  doctors: {
    register: `${API_PREFIX}/doctors`,
    upcomingAppointments: `${API_PREFIX}/doctors/me/appointments/upcoming`,
  },

  nurses: {
    register: `${API_PREFIX}/nurses`,
  },

  staffMembers: {
    register: `${API_PREFIX}/staff-members`,
  },

  administrators: {
    facilities: `${API_PREFIX}/administrators/facilities`,
    users: `${API_PREFIX}/administrators/users`,
    user: (id: string) => `${API_PREFIX}/administrators/users/${encodeURIComponent(id)}`,
    register: `${API_PREFIX}/administrators`,
    test: `${API_PREFIX}/administrators/admin-test`,
  },
} as const
