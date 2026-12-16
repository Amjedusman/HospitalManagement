import { useState, type FormEvent, type InputHTMLAttributes } from 'react'

import type { ApiError } from '@/services/api/apiClient'
import type { PatientProfile } from '../services/patientProfileService'
import { errorNotice, field, panel, primaryButton, secondaryButton } from '@/components/uiClasses'

type FieldErrors = Record<string, string>

interface ProfileFormProps {
  profile: PatientProfile
  saving: boolean
  error: ApiError | null
  onSave: (profile: PatientProfile) => void
  onCancel: () => void
}

function getFieldErrors(errors: unknown): FieldErrors {
  if (!errors || typeof errors !== 'object') return {}

  const fields: FieldErrors = {}
  for (const [key, messages] of Object.entries(errors)) {
    if (Array.isArray(messages) && typeof messages[0] === 'string') {
      fields[key.replace(/^\$\./, '').toLowerCase()] = messages[0]
    }
  }
  return fields
}

function validPhone(value: string): boolean {
  const phone = value.trim()
  return phone.length <= 20 &&
    /^[0-9+()\s-]+$/.test(phone) &&
    phone.replace(/[^0-9]/g, '').length >= 7
}

interface FieldProps extends InputHTMLAttributes<HTMLInputElement> {
  name: string
  label: string
  errors: FieldErrors
}

function Field({ name, label, errors, ...inputProps }: FieldProps) {
  const id = `profile-${name}`
  const error = errors[name.toLowerCase()]

  return (
    <div className="grid min-w-0 gap-1.5 text-sm font-medium">
      <label htmlFor={id}>{label}</label>
      <input className={field}
        {...inputProps}
        id={id}
        name={name}
        aria-invalid={error ? true : undefined}
        aria-describedby={error ? `${id}-error` : undefined}
      />
      {error && <span id={`${id}-error`} className={errorNotice}>{error}</span>}
    </div>
  )
}

export default function PatientProfileForm({
  profile, saving, error, onSave, onCancel,
}: ProfileFormProps) {
  const [draft, setDraft] = useState(profile)
  const [phoneErrors, setPhoneErrors] = useState<FieldErrors>({})
  const errors = { ...getFieldErrors(error?.errors), ...phoneErrors }
  const { demographics, contactInformation, emergencyContact } = draft
  const { address } = contactInformation

  const changeDemographics = (values: Partial<PatientProfile['demographics']>) =>
    setDraft(({ demographics, ...current }) => ({
      ...current,
      demographics: { ...demographics, ...values },
    }))

  const changeContact = (values: Partial<PatientProfile['contactInformation']>) =>
    setDraft(({ contactInformation, ...current }) => ({
      ...current,
      contactInformation: { ...contactInformation, ...values },
    }))

  const changeEmergency = (value: PatientProfile['emergencyContact']) =>
    setDraft((current) => ({ ...current, emergencyContact: value }))

  const prepareToSave = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const validation: FieldErrors = {}
    if (!validPhone(contactInformation.phoneNumber)) {
      validation['contactinformation.phonenumber'] = 'Enter a phone number with at least seven digits.'
    }
    if (emergencyContact && !validPhone(emergencyContact.phoneNumber)) {
      validation['emergencycontact.phonenumber'] = 'Enter a phone number with at least seven digits.'
    }
    setPhoneErrors(validation)
    if (Object.keys(validation).length === 0) onSave(draft)
  }

  return (
    <form className="grid gap-4" onSubmit={prepareToSave}>
      <fieldset className={panel + ' space-y-3'} disabled={saving}>
        <legend className="px-1 text-base font-semibold">Personal information</legend>
        <div className="grid gap-4 text-sm sm:grid-cols-2 [&_dt]:font-semibold [&_dd]:wrap-anywhere [&_dd]:text-muted">
          <Field label="First name" name="demographics.firstName" errors={errors}
            value={demographics.firstName} onChange={(e) => changeDemographics({ firstName: e.target.value })}
            autoComplete="given-name" required maxLength={100} />
          <Field label="Last name" name="demographics.lastName" errors={errors}
            value={demographics.lastName} onChange={(e) => changeDemographics({ lastName: e.target.value })}
            autoComplete="family-name" required maxLength={100} />
          <Field label="Date of birth" name="demographics.dateOfBirth" errors={errors}
            value={demographics.dateOfBirth} onChange={(e) => changeDemographics({ dateOfBirth: e.target.value })}
            type="date" autoComplete="bday" required max={new Date().toISOString().slice(0, 10)} />
        </div>
      </fieldset>

      <fieldset className={panel + ' space-y-3'} disabled={saving}>
        <legend className="px-1 text-base font-semibold">Contact information</legend>
        <div className="grid gap-4 text-sm sm:grid-cols-2 [&_dt]:font-semibold [&_dd]:wrap-anywhere [&_dd]:text-muted">
          <Field label="Healthcare contact email" name="contactInformation.email" errors={errors}
            value={contactInformation.email} onChange={(e) => changeContact({ email: e.target.value })}
            type="email" autoComplete="email" required maxLength={254} />
          <Field label="Phone number" name="contactInformation.phoneNumber" errors={errors}
            value={contactInformation.phoneNumber} onChange={(e) => changeContact({ phoneNumber: e.target.value })}
            type="tel" autoComplete="tel" required maxLength={20} />
        </div>
      </fieldset>

      <fieldset className={panel + ' space-y-3'} disabled={saving}>
        <legend className="px-1 text-base font-semibold">Address</legend>
        {address ? (
          <>
            <div className="grid gap-4 text-sm sm:grid-cols-2 [&_dt]:font-semibold [&_dd]:wrap-anywhere [&_dd]:text-muted">
              <Field label="Street" name="contactInformation.address.street" errors={errors}
                value={address.street} onChange={(e) => changeContact({ address: { ...address, street: e.target.value } })}
                autoComplete="address-line1" required maxLength={200} />
              <Field label="City" name="contactInformation.address.city" errors={errors}
                value={address.city} onChange={(e) => changeContact({ address: { ...address, city: e.target.value } })}
                autoComplete="address-level2" required maxLength={100} />
              <Field label="State or region (optional)" name="contactInformation.address.state" errors={errors}
                value={address.state} onChange={(e) => changeContact({ address: { ...address, state: e.target.value } })}
                autoComplete="address-level1" maxLength={100} />
              <Field label="Postal code (optional)" name="contactInformation.address.postalCode" errors={errors}
                value={address.postalCode} onChange={(e) => changeContact({ address: { ...address, postalCode: e.target.value } })}
                autoComplete="postal-code" maxLength={20} />
              <Field label="Country" name="contactInformation.address.country" errors={errors}
                value={address.country} onChange={(e) => changeContact({ address: { ...address, country: e.target.value } })}
                autoComplete="country-name" required maxLength={100} />
            </div>
            <button className={secondaryButton} type="button" onClick={() => changeContact({ address: null })}>Remove address</button>
          </>
        ) : (
          <button className={secondaryButton} type="button" onClick={() => changeContact({
            address: { street: '', city: '', country: '', state: '', postalCode: '' },
          })}>Add address</button>
        )}
      </fieldset>

      <fieldset className={panel + ' space-y-3'} disabled={saving}>
        <legend className="px-1 text-base font-semibold">Emergency contact</legend>
        {emergencyContact ? (
          <>
            <div className="grid gap-4 text-sm sm:grid-cols-2 [&_dt]:font-semibold [&_dd]:wrap-anywhere [&_dd]:text-muted">
              <Field label="Emergency contact name" name="emergencyContact.name" errors={errors}
                value={emergencyContact.name} onChange={(e) => changeEmergency({ ...emergencyContact, name: e.target.value })}
                required maxLength={100} />
              <Field label="Relationship" name="emergencyContact.relationship" errors={errors}
                value={emergencyContact.relationship} onChange={(e) => changeEmergency({ ...emergencyContact, relationship: e.target.value })}
                required maxLength={50} />
              <Field label="Emergency contact phone" name="emergencyContact.phoneNumber" errors={errors}
                value={emergencyContact.phoneNumber} onChange={(e) => changeEmergency({ ...emergencyContact, phoneNumber: e.target.value })}
                type="tel" required maxLength={20} />
            </div>
            <button className={secondaryButton} type="button" onClick={() => changeEmergency(null)}>Remove emergency contact</button>
          </>
        ) : (
          <button className={secondaryButton} type="button" onClick={() => changeEmergency({ name: '', relationship: '', phoneNumber: '' })}>
            Add emergency contact
          </button>
        )}
      </fieldset>

      {error && <p className={errorNotice} role="alert">{error.message || 'Unable to save your profile.'}</p>}
      <div className="flex flex-wrap items-center gap-2">
        <button className={primaryButton} type="submit" disabled={saving}>
          {saving ? 'Saving…' : 'Save changes'}
        </button>
        <button className={secondaryButton} type="button" disabled={saving} onClick={onCancel}>Cancel</button>
      </div>
    </form>
  )
}
