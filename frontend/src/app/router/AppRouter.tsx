
import { Route, Routes } from 'react-router-dom'

import PublicLayout from '@/app/layouts/PublicLayout'
import AuthLayout from '@/app/layouts/AuthLayout'
import DashboardLayout from '@/app/layouts/DashboardLayout'

import HomePage from '@/pages/HomePage'
import NotFoundPage from '@/pages/NotFoundPage'
import UnauthorizedPage from '@/pages/UnauthorizedPage'

import LoginPage from '@/features/auth/pages/LoginPage'

import AdministratorDashboard from '@/features/administrators/pages/AdministratorDashboard'
import AdministratorRegistrationPage from '@/features/administrators/pages/AdministratorRegistrationPage'
import UserCategoryPage from '@/features/administrators/pages/UserCategoryPage'
import UserDetailsPage from '@/features/administrators/pages/UserDetailsPage'
import { FacilitiesPage, FacilityPage } from '@/features/administrators/pages/FacilityManagementPage'
import { userCategories } from '@/features/administrators/userCategories'
import DoctorDashboard from '@/features/doctors/pages/DoctorDashboard'
import NurseDashboard from '@/features/nurses/pages/NurseDashboard'
import PatientDashboard from '@/features/patients/pages/PatientDashboard'
import PatientProfilePage from '@/features/patients/pages/PatientProfilePage'
import AppointmentRequestListPage from '@/features/appointment-requests/pages/AppointmentRequestListPage'
import AppointmentRequestFormPage from '@/features/appointment-requests/pages/AppointmentRequestFormPage'
import AppointmentRequestDetailPage from '@/features/appointment-requests/pages/AppointmentRequestDetailPage'
import { appointmentRequestsPath } from '@/features/appointment-requests/services/appointmentRequestService'
import StaffDashboard from '@/features/staff-members/pages/StaffDashboard'
import StaffPatientsPage from '@/features/staff-members/pages/StaffPatientsPage'
import StaffRegistrationPage from '@/features/staff-members/pages/StaffRegistrationPage'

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
            <Route path="/admin/register" element={<AdministratorRegistrationPage />} />
            <Route path="/admin/facilities" element={<FacilitiesPage />} />
            <Route path="/admin/facilities/:facilityId" element={<FacilityPage />} />
            {userCategories.map((category) => (
              <Route key={category.slug} path={`/admin/users/${category.slug}`}>
                <Route index element={<UserCategoryPage key={category.slug} category={category} />} />
                <Route path=":userId" element={<UserDetailsPage category={category} />} />
              </Route>
            ))}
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
            <Route path="/staff/patients" element={<StaffPatientsPage />} />
            <Route path="/staff/patients/register" element={<StaffRegistrationPage />} />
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
