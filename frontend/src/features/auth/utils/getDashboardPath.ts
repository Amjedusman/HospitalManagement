
export function getDashboardPath(role: string): string {
  const dashboardPaths: Record<string, string> = {
    Administrator: '/admin/dashboard',
    Doctor: '/doctor/dashboard',
    Nurse: '/nurse/dashboard',
    StaffMember: '/staff/dashboard',
    Patient: '/patient/dashboard',
  }

  return Object.hasOwn(dashboardPaths, role) ? dashboardPaths[role] : '/unauthorized'
}
