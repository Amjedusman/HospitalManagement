import { useRef, useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { userDirectoryKey } from '@/features/administrators/services/userDirectoryService'
import { staffRoles, type DirectoryRole } from '@/features/administrators/userCategories'
import { accessTokenStore } from '@/features/auth/services/accessTokenStore'
import { patientDirectoryKey } from '@/features/staff-members/services/patientDirectoryService'
import type { ApiError } from '@/services/api/apiClient'
import { departments } from '@/shared/constants/departments'
import { listRegistrationFacilities, registerUser, type PatientRegistration, type Registration } from '../services/registrationService'
import { errorNotice, field, primaryButton, secondaryButton, successNotice } from '@/components/uiClasses'

export default function RegistrationForm({ accountId, role, label }: {
  accountId: string; role: DirectoryRole; label: string
}) {
  const queryClient = useQueryClient()
  const submitting = useRef(false)
  const [validation, setValidation] = useState<string | null>(null)
  const needsFacilities = role === 'Doctor' || role === 'Nurse'
  const facilities = useQuery({
    queryKey: ['registration-facilities', accountId],
    queryFn: ({ signal }) => listRegistrationFacilities(accountId, signal),
    enabled: needsFacilities && !!accountId,
    retry: false,
  })
  const facilityOptions = facilities.isError ? undefined : facilities.data
  const mutation = useMutation<void, ApiError, Registration>({
    mutationFn: (request) => registerUser(accountId, request),
    retry: false,
  })

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (submitting.current) return
    mutation.reset()
    setValidation(null)
    const form = event.currentTarget
    const fields = new FormData(form)
    const read = (name: string) => String(fields.get(name) ?? '').trim()
    const account = { email: read('email'), password: String(fields.get('password') ?? '') }
    const name = { firstName: read('firstName'), lastName: read('lastName') }
    const facilityIds = fields.getAll('facilityId').map(String)
    if (needsFacilities && (!facilityIds.length || facilityIds.some((id) => !facilityOptions?.some((option) => option.id === id)))) {
      setValidation('Select at least one available facility.')
      return
    }
    let request: Registration
    switch (role) {
      case 'Patient': {
        const address = {
          street: read('street'), city: read('city'), state: read('state'),
          postalCode: read('postalCode'), country: read('country'),
        }
        const emergencyContact = {
          name: read('emergencyName'), relationship: read('relationship'), phoneNumber: read('emergencyPhone'),
        }
        const addressStarted = Object.values(address).some(Boolean)
        const emergencyStarted = Object.values(emergencyContact).some(Boolean)
        if (addressStarted && (!address.street || !address.city || !address.country)) {
          setValidation('Enter a street, city and country for the optional address.')
          return
        }
        if (emergencyStarted && Object.values(emergencyContact).some((value) => !value)) {
          setValidation('Complete all three emergency contact fields or leave them blank.')
          return
        }
        const input: PatientRegistration = {
          account, demographics: { ...name, dateOfBirth: read('dateOfBirth') },
          contactInformation: { phoneNumber: read('phoneNumber'), address: addressStarted ? address : undefined },
          emergencyContact: emergencyStarted ? emergencyContact : undefined,
        }
        request = { kind: 'Patient', input }
        break
      }
      case 'Doctor':
        request = { kind: 'Doctor', input: { account, doctor: { ...name, department: read('department'), facilityIds } } }
        break
      case 'Nurse':
        request = { kind: 'Nurse', input: { account, nurse: { ...name, facilityIds } } }
        break
      case 'StaffMember': {
        const choice = staffRoles.find((option) => option.value === read('staffRole'))
        if (!choice) { setValidation('Select a staff role.'); return }
        request = { kind: 'StaffMember', input: { account, staffMember: { ...name, staffRole: choice.value } } }
        break
      }
      case 'Administrator':
        request = { kind: 'Administrator', input: { account, administrator: name } }
        break
    }
    submitting.current = true
    try {
      await mutation.mutateAsync(request)
      if (accessTokenStore.getAccountId() !== accountId) return
      form.reset()
      void queryClient.invalidateQueries({ queryKey: userDirectoryKey(accountId) })
      if (role === 'Patient') void queryClient.invalidateQueries({ queryKey: patientDirectoryKey(accountId) })
    } catch {
      // The mutation exposes the existing API error.
    } finally {
      submitting.current = false
    }
  }

  const fieldErrors = mutation.error?.errors
  const messages = fieldErrors && typeof fieldErrors === 'object'
    ? Object.entries(fieldErrors).flatMap(([field, values]) =>
      Array.isArray(values) ? values.filter((value) => typeof value === 'string')
        .map((value) => (field ? field.replace(/^\$\.?/, '') + ' — ' : '') + value) : [])
    : []

  return (
    <form onSubmit={submit} className="mt-4 grid gap-5" aria-busy={mutation.isPending}>
      <p className="text-sm text-muted">Fields marked * are required.</p>
      {mutation.isSuccess && <p className={successNotice} role="status">{label} registered successfully.</p>}
      {(validation || mutation.error) && <div className={errorNotice} role="alert">
        <p>{validation ?? mutation.error?.message}</p>
        {messages.length > 0 && <ul>{messages.map((message, index) => <li key={index}>{message}</li>)}</ul>}
      </div>}
      <fieldset className="min-w-0 space-y-4" disabled={mutation.isPending}>
        <legend className="px-1 text-base font-semibold">Account and profile</legend>
        <div className="grid gap-4 sm:grid-cols-2 [&_label]:grid [&_label]:min-w-0 [&_label]:gap-1.5 [&_label]:text-sm [&_label]:font-medium">
          <label>First name *<input className={field} name="firstName" required maxLength={100} /></label>
          <label>Last name *<input className={field} name="lastName" required maxLength={100} /></label>
          <label>Account email *<input className={field} name="email" type="email" required maxLength={254} autoComplete="off" /></label>
          <label>Password *<input className={field} name="password" type="password" required autoComplete="new-password" /></label>
          {role === 'Doctor' && <label>Department *
            <select className={field} name="department" required defaultValue="">
              <option value="" disabled>Select department</option>
              {departments.map((department) => <option key={department}>{department}</option>)}
            </select>
          </label>}
          {role === 'StaffMember' && <label>Staff role *
            <select className={field} name="staffRole" required defaultValue="">
              <option value="" disabled>Select staff role</option>
              {staffRoles.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
            </select>
          </label>}
          {role === 'Patient' && <>
            <label>Date of birth *<input className={field} name="dateOfBirth" type="date" max={new Date().toISOString().slice(0, 10)} required /></label>
            <label>Phone number *<input className={field} name="phoneNumber" type="tel" required minLength={7} maxLength={20} /></label>
          </>}
        </div>
        {role === 'Patient' && <>
          <details className="rounded-lg border border-line p-3 [&_summary]:min-h-10 [&_summary]:cursor-pointer [&_summary]:font-semibold [&_summary]:text-brand">
            <summary>Address (optional)</summary>
            <div className="grid gap-4 sm:grid-cols-2 [&_label]:grid [&_label]:min-w-0 [&_label]:gap-1.5 [&_label]:text-sm [&_label]:font-medium">
              <label>Street<input className={field} name="street" /></label><label>City<input className={field} name="city" /></label>
              <label>State<input className={field} name="state" /></label><label>Postal code<input className={field} name="postalCode" /></label>
              <label>Country<input className={field} name="country" /></label>
            </div>
          </details>
          <details className="rounded-lg border border-line p-3 [&_summary]:min-h-10 [&_summary]:cursor-pointer [&_summary]:font-semibold [&_summary]:text-brand">
            <summary>Emergency contact (optional)</summary>
            <div className="grid gap-4 sm:grid-cols-2 [&_label]:grid [&_label]:min-w-0 [&_label]:gap-1.5 [&_label]:text-sm [&_label]:font-medium">
              <label>Name<input className={field} name="emergencyName" /></label><label>Relationship<input className={field} name="relationship" /></label>
              <label>Phone number<input className={field} name="emergencyPhone" type="tel" minLength={7} maxLength={20} /></label>
            </div>
          </details>
        </>}
      </fieldset>
      {needsFacilities && <fieldset disabled={mutation.isPending} className="grid min-w-0 gap-2 rounded-lg border border-line p-3">
        <legend className="px-1 text-base font-semibold">Facilities *</legend>
        {facilities.isPending && <p role="status">Loading facilities…</p>}
        {facilities.isError && <div role="alert">
          <p>Facilities could not be loaded.</p>
          <button type="button" className={secondaryButton} onClick={() => void facilities.refetch()}>Retry</button>
        </div>}
        {facilityOptions?.length === 0 && <p role="status">No facilities have been provisioned.</p>}
        {facilityOptions?.map((facility) => <label key={facility.id} className="flex min-h-11 items-center gap-2 rounded-lg px-2 text-sm wrap-anywhere hover:bg-brand-soft">
          <input className="size-4 shrink-0 accent-brand" type="checkbox" name="facilityId" value={facility.id} />
          {facility.name}
        </label>)}
      </fieldset>}
      <button className={primaryButton} disabled={mutation.isPending || (needsFacilities && !facilityOptions?.length)} type="submit">
        {mutation.isPending ? 'Registering…' : 'Register ' + label.toLowerCase()}
      </button>
    </form>
  )
}
