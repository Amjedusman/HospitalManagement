
import { Route, Routes } from 'react-router-dom'

import PublicLayout from '@/app/layouts/PublicLayout'
import AuthLayout from '@/app/layouts/AuthLayout'
import DashboardLayout from '@/app/layouts/DashboardLayout'

import HomePage from '@/pages/HomePage'
import NotFoundPage from '@/pages/NotFoundPage'
import UnauthorizedPage from '@/pages/UnauthorizedPage'

import LoginPage from '@/features/auth/pages/LoginPage'

import AdministratorDashboard from '@/features/administrators/pages/AdministratorDashboard'
import DoctorDashboard from '@/features/doctors/pages/DoctorDashboard'
import NurseDashboard from '@/features/nurses/pages/NurseDashboard'
import PatientDashboard from '@/features/patients/pages/PatientDashboard'
import PatientProfilePage from '@/features/patients/pages/PatientProfilePage'
import AppointmentRequestListPage from '@/features/appointment-requests/pages/AppointmentRequestListPage'
import AppointmentRequestFormPage from '@/features/appointment-requests/pages/AppointmentRequestFormPage'
import AppointmentRequestDetailPage from '@/features/appointment-requests/pages/AppointmentRequestDetailPage'
import { appointmentRequestsPath } from '@/features/appointment-requests/services/appointmentRequestService'
import StaffDashboard from '@/features/staff-members/pages/StaffDashboard'

import ProtectedRoute from './ProtectedRoute'
import RoleBasedRoute from './RoleBasedRoute'

export default function AppRouter() {
  return (
    <Routes>
      {/* Public routes */}
      <Route element={<PublicLayout />}>
        <Route path="/" element={<HomePage />} />
        <Route path="/unauthorized" element={<UnauthorizedPage />} />
      </Route>

      {/* Authentication routes */}
      <Route element={<AuthLayout />}>
        <Route path="/login" element={<LoginPage />} />
      </Route>

      {/* All authenticated routes */}
      <Route element={<ProtectedRoute />}>
        <Route element={<DashboardLayout />}>

          {/* Administrator */}
          <Route element={<RoleBasedRoute allowedRoles={['Administrator']} />}>
            <Route
              path="/admin/dashboard"
              element={<AdministratorDashboard />}
            />
          </Route>

          {/* Doctor */}
          <Route element={<RoleBasedRoute allowedRoles={['Doctor']} />}>
            <Route
              path="/doctor/dashboard"
              element={<DoctorDashboard />}
            />
          </Route>

          {/* Nurse */}
          <Route element={<RoleBasedRoute allowedRoles={['Nurse']} />}>
            <Route
              path="/nurse/dashboard"
              element={<NurseDashboard />}
            />
          </Route>

          {/* Staff Member */}
          <Route element={<RoleBasedRoute allowedRoles={['StaffMember']} />}>
            <Route
              path="/staff/dashboard"
              element={<StaffDashboard />}
            />
          </Route>

          {/* Patient */}
          <Route element={<RoleBasedRoute allowedRoles={['Patient']} />}>
            <Route
              path="/patient/dashboard"
              element={<PatientDashboard />}
            />
            <Route path="/patient/profile" element={<PatientProfilePage />} />
            <Route path={appointmentRequestsPath} element={<AppointmentRequestListPage />} />
            <Route path={appointmentRequestsPath + '/new'} element={<AppointmentRequestFormPage />} />
            <Route path={appointmentRequestsPath + '/:requestId/draft'} element={<AppointmentRequestFormPage />} />
            <Route path={appointmentRequestsPath + '/:requestId'} element={<AppointmentRequestDetailPage />} />
          </Route>

        </Route>
      </Route>

      {/* 404 */}
      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  )
}
