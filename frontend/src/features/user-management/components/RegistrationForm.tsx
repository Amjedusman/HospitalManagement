import { useRef, useState, type FormEvent } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { userDirectoryKey } from '@/features/administrators/services/userDirectoryService'
import { staffRoles, type DirectoryRole } from '@/features/administrators/userCategories'
import { accessTokenStore } from '@/features/auth/services/accessTokenStore'
import { patientDirectoryKey } from '@/features/staff-members/services/patientDirectoryService'
import type { ApiError } from '@/services/api/apiClient'
import { departments } from '@/shared/constants/departments'
import { listRegistrationFacilities, registerUser, type PatientRegistration, type Registration } from '../services/registrationService'
import styles from '../UserManagement.module.scss'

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
    <form onSubmit={submit} className={styles.form} aria-busy={mutation.isPending}>
      <p className={styles.muted}>Fields marked * are required.</p>
      {mutation.isSuccess && <p className={styles.success} role="status">{label} registered successfully.</p>}
      {(validation || mutation.error) && <div className={styles.error} role="alert">
        <p>{validation ?? mutation.error?.message}</p>
        {messages.length > 0 && <ul>{messages.map((message, index) => <li key={index}>{message}</li>)}</ul>}
      </div>}
      <fieldset disabled={mutation.isPending}>
        <legend>Account and profile</legend>
        <div className={styles.fields}>
          <label>First name *<input name="firstName" required maxLength={100} /></label>
          <label>Last name *<input name="lastName" required maxLength={100} /></label>
          <label>Account email *<input name="email" type="email" required maxLength={254} autoComplete="off" /></label>
          <label>Password *<input name="password" type="password" required autoComplete="new-password" /></label>
          {role === 'Doctor' && <label>Department *
            <select name="department" required defaultValue="">
              <option value="" disabled>Select department</option>
              {departments.map((department) => <option key={department}>{department}</option>)}
            </select>
          </label>}
          {role === 'StaffMember' && <label>Staff role *
            <select name="staffRole" required defaultValue="">
              <option value="" disabled>Select staff role</option>
              {staffRoles.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}
            </select>
          </label>}
          {role === 'Patient' && <>
            <label>Date of birth *<input name="dateOfBirth" type="date" max={new Date().toISOString().slice(0, 10)} required /></label>
            <label>Phone number *<input name="phoneNumber" type="tel" required minLength={7} maxLength={20} /></label>
          </>}
        </div>
        {role === 'Patient' && <>
          <details className={styles.optional}>
            <summary>Address (optional)</summary>
            <div className={styles.fields}>
              <label>Street<input name="street" /></label><label>City<input name="city" /></label>
              <label>State<input name="state" /></label><label>Postal code<input name="postalCode" /></label>
              <label>Country<input name="country" /></label>
            </div>
          </details>
          <details className={styles.optional}>
            <summary>Emergency contact (optional)</summary>
            <div className={styles.fields}>
              <label>Name<input name="emergencyName" /></label><label>Relationship<input name="relationship" /></label>
              <label>Phone number<input name="emergencyPhone" type="tel" minLength={7} maxLength={20} /></label>
            </div>
          </details>
        </>}
      </fieldset>
      {needsFacilities && <fieldset disabled={mutation.isPending} className={styles.facilities}>
        <legend>Facilities *</legend>
        {facilities.isPending && <p role="status">Loading facilities…</p>}
        {facilities.isError && <div role="alert">
          <p>Facilities could not be loaded.</p>
          <button type="button" className={styles.secondary} onClick={() => void facilities.refetch()}>Retry</button>
        </div>}
        {facilityOptions?.length === 0 && <p role="status">No facilities have been provisioned.</p>}
        {facilityOptions?.map((facility) => <label key={facility.id}>
          <input type="checkbox" name="facilityId" value={facility.id} />
          {facility.name}
        </label>)}
      </fieldset>}
      <button className={styles.primary} disabled={mutation.isPending || (needsFacilities && !facilityOptions?.length)} type="submit">
        {mutation.isPending ? 'Registering…' : 'Register ' + label.toLowerCase()}
      </button>
    </form>
  )
}
