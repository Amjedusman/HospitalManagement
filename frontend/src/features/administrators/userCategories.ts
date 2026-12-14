export const userCategories = [
  { slug: 'patients', role: 'Patient', label: 'Patients', count: 'patients' },
  { slug: 'doctors', role: 'Doctor', label: 'Doctors', count: 'doctors' },
  { slug: 'nurses', role: 'Nurse', label: 'Nurses', count: 'nurses' },
  { slug: 'staff-members', role: 'StaffMember', label: 'Staff Members', count: 'staffMembers' },
  { slug: 'administrators', role: 'Administrator', label: 'Administrators', count: 'administrators' },
] as const

export type DirectoryRole = (typeof userCategories)[number]['role']

export const staffRoles = [
  { value: 'Receptionist', label: 'Receptionist' },
  { value: 'InsuranceVerifier', label: 'Insurance verifier' },
  { value: 'MedicalRecordsStaff', label: 'Medical records staff' },
  { value: 'BillingStaff', label: 'Billing staff' },
] as const
