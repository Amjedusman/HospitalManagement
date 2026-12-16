import { useState, type FormEvent, type ReactNode } from 'react'
import { useQuery } from '@tanstack/react-query'
import { departments } from '@/shared/constants/departments'
import type { ApiError } from '@/services/api/apiClient'
import {
  allergyStatuses, allergyText, pregnancyStatuses, preferredTimes, selectionText, visitTypes,
  appointmentRequestService, appointmentRequestsKey,
  type AllergyStatus, type PregnancyStatus,
  type AppointmentRequestInput, type PreferenceOptions,
} from '../services/appointmentRequestService'
import ClinicalCataloguePicker from './ClinicalCataloguePicker'
import { errorNotice, field, panel, primaryButton, secondaryButton } from '@/components/uiClasses'

type FieldErrors = Record<string, string[]>
type WriteMode = 'draft' | 'submit'

interface FormProps {
  accountId: string
  initial: AppointmentRequestInput
  options: PreferenceOptions | undefined
  optionsPending: boolean
  optionsFailed: boolean
  retryOptions: () => void
  busy: WriteMode | null
  error: ApiError | null
  onWrite: (mode: WriteMode, data: AppointmentRequestInput, accuracyConfirmed: boolean) => void
}

const steps = ['Visit', 'Clinical context', 'Preferences', 'Review and consent'] as const

const fieldLabels: Record<string, string> = {
  'visitDetails.reasonSelection': 'Reason for visit',
  'visitDetails.symptomSelection': 'Symptoms',
  'visitDetails.durationInDays': 'Symptom duration',
  'visitDetails.symptomOnset': 'Symptom onset',
  'visitDetails.visitType': 'Visit type',
  'clinicalContext.medicalHistorySelection': 'Medical history',
  'clinicalContext.currentMedicationSelection': 'Current medications',
  'clinicalContext.allergyReport': 'Allergies',
  'clinicalContext.pregnancyStatus': 'Pregnancy status',
  'appointmentPreferences.earliestDate': 'Earliest date',
  'appointmentPreferences.latestDate': 'Latest date',
  'appointmentPreferences.preferredTimeOfDay': 'Time of day',
  'appointmentPreferences.preferredDoctorId': 'Preferred doctor',
  'appointmentPreferences.preferredFacilityId': 'Facility',
  'appointmentPreferences.department': 'Department',
  triageConsentGranted: 'Triage consent',
  accuracyConfirmed: 'Accuracy confirmation',
}

function formatFieldLabel(field: string) {
  const match = Object.keys(fieldLabels).find((key) =>
    field === key || field.startsWith(key + '.') || field.startsWith(key + '['))
  return match ? fieldLabels[match] + ': ' : ''
}

function getApiFieldErrors(value: unknown): FieldErrors {
  if (!value || typeof value !== 'object') return {}

  return Object.fromEntries(
    Object.entries(value).flatMap(([path, messages]) => {
      if (!Array.isArray(messages)) return []
      const visible = messages.filter((message): message is string => typeof message === 'string')
      return visible.length ? [[path.replace(/^\$\./, ''), visible]] : []
    }),
  )
}

function visitErrors(visit: AppointmentRequestInput['visitDetails'], submitting: boolean): FieldErrors {
  const errors: FieldErrors = {}
  if (!visit.reasonSelection.option && !visit.reasonSelection.otherText?.trim()) {
    errors['visitDetails.reasonSelection'] = ['Select a reason or describe another reason.']
  }
  if (!visit.symptomSelection.options.length && !visit.symptomSelection.otherText?.trim()) {
    errors['visitDetails.symptomSelection'] = ['Select a symptom or describe another symptom.']
  }
  if (visit.durationInDays != null && (!Number.isInteger(visit.durationInDays) || visit.durationInDays < 0)) {
    errors['visitDetails.durationInDays'] = ['Enter zero or a positive whole number.']
  }
  if (visit.symptomOnset && visit.symptomOnset > new Date().toISOString().slice(0, 10)) {
    errors['visitDetails.symptomOnset'] = ['Symptom onset cannot be in the future.']
  }
  if (submitting && !visit.visitType) errors['visitDetails.visitType'] = ['Select a visit type.']
  return errors
}

function clinicalErrors(clinical: AppointmentRequestInput['clinicalContext']): FieldErrors {
  const report = clinical.allergyReport
  if (report.status === 'Reported' && !report.options.length && !report.otherText?.trim()) {
    return { 'clinicalContext.allergyReport': ['Select an allergy or describe another allergy.'] }
  }
  return {}
}

function preferenceErrors(
  preferences: AppointmentRequestInput['appointmentPreferences'], submitting: boolean, requiresDoctor: boolean,
): FieldErrors {
  const errors: FieldErrors = {}
  if (submitting && !preferences.earliestDate) {
    errors['appointmentPreferences.earliestDate'] = ['Select an earliest date.']
  }
  if (submitting && !preferences.preferredFacilityId)
    errors['appointmentPreferences.preferredFacilityId'] = ['Select a facility.']
  if (submitting && requiresDoctor) {
    if (!preferences.department) errors['appointmentPreferences.department'] = ['Select a department.']
    if (!preferences.preferredDoctorId) errors['appointmentPreferences.preferredDoctorId'] = ['Select a doctor.']
  }
  if (preferences.earliestDate && preferences.latestDate && preferences.latestDate < preferences.earliestDate) {
    errors['appointmentPreferences.latestDate'] = ['Latest date cannot be before earliest date.']
  }
  return errors
}

function Field({ label, children }: { label: string; children: ReactNode }) {
  return <label className="grid min-w-0 gap-1.5 text-sm font-medium"><span>{label}</span>{children}</label>
}

export default function AppointmentRequestForm({
  accountId, initial, options, optionsPending, optionsFailed, retryOptions, busy, error, onWrite,
}: FormProps) {
  const [draft, setDraft] = useState(initial)
  const [step, setStep] = useState(0)
  const [accuracyConfirmed, setAccuracyConfirmed] = useState(false)
  const [validation, setValidation] = useState<FieldErrors>({})
  const { visitDetails: visit, clinicalContext: clinical, appointmentPreferences: preferences } = draft
  const { preferredFacilityId, department, preferredDoctorId } = preferences
  const requiresDoctor = visit.visitType === 'Consultation' || visit.visitType === 'FollowUp' || visit.visitType === 'Procedure'
  const hasDoctorFilters = requiresDoctor && !!preferredFacilityId && !!department
  const doctors = useQuery({
    queryKey: [...appointmentRequestsKey(accountId), 'doctors', preferredFacilityId, department],
    queryFn: ({ signal }) => appointmentRequestService.doctorOptions(accountId, preferredFacilityId!, department!, signal),
    enabled: hasDoctorFilters,
    staleTime: 0,
    gcTime: 0,
    retry: false,
  })
  const availableDoctors = doctors.isError ? undefined : doctors.data
  const selectedDoctor = availableDoctors?.find((doctor) => doctor.id === preferredDoctorId)
  const review = step === steps.length - 1

  const changeGroup = <T extends 'visitDetails' | 'clinicalContext' | 'appointmentPreferences'>(
    group: T, values: Partial<AppointmentRequestInput[T]>,
  ) => setDraft((current) => ({ ...current, [group]: { ...current[group], ...values } }))

  const write = (mode: WriteMode) => {
    const submitting = mode === 'submit'
    const errors = { ...visitErrors(visit, submitting), ...clinicalErrors(clinical), ...preferenceErrors(preferences, submitting, requiresDoctor) }
    if (submitting && requiresDoctor && preferredDoctorId && !selectedDoctor)
      errors['appointmentPreferences.preferredDoctorId'] = ['Select an active doctor assigned to this facility and department.']
    if (submitting && !draft.triageConsentGranted) errors.triageConsentGranted = ['Give consent before submitting.']
    if (submitting && !accuracyConfirmed) errors.accuracyConfirmed = ['Confirm the information is accurate.']
    setValidation(errors)
    if (!Object.keys(errors).length) {
      const doctorlessVisit = visit.visitType === 'Lab' || visit.visitType === 'Immunization'
      const input = doctorlessVisit ? {
        ...draft,
        appointmentPreferences: { ...preferences, department: null, preferredDoctorId: null },
      } : draft
      onWrite(mode, input, accuracyConfirmed)
    }
  }

  const next = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (review) {
      write('submit')
      return
    }

    const errors = step === 0 ? visitErrors(visit, false) :
      step === 1 ? clinicalErrors(clinical) : step === 2 ? preferenceErrors(preferences, false, requiresDoctor) : {}
    setValidation(errors)
    if (!Object.keys(errors).length) setStep(step + 1)
  }

  const allErrors = { ...getApiFieldErrors(error?.errors), ...validation }

  return (
    <form className="grid gap-4" onSubmit={next} noValidate aria-busy={busy !== null}>
      <ol className="grid grid-cols-2 gap-2 text-sm sm:grid-cols-4" aria-label="Request progress">
        {steps.map((label, index) => (
          <li key={label} aria-current={index === step ? 'step' : undefined}
            className="rounded-lg border border-line px-3 py-2 text-muted aria-[current=step]:border-brand aria-[current=step]:bg-brand-soft aria-[current=step]:font-semibold aria-[current=step]:text-brand-dark">
            {label}
          </li>
        ))}
      </ol>

      {(error || Object.keys(allErrors).length > 0) && (
        <div className={errorNotice} role="alert">
          <p>{error?.message || 'Review the following fields.'}</p>
          <ul>
            {Object.entries(allErrors).flatMap(([field, messages]) =>
              messages.map((message, index) => (
                <li key={field + ':' + index}>{formatFieldLabel(field)}{message}</li>
              )))}
          </ul>
        </div>
      )}

      <fieldset className={panel + ' space-y-3'} disabled={busy !== null}>
        <legend className="px-1 text-base font-semibold">{steps[step]}</legend>
        {step === 0 && (
          <div className="grid gap-4">
            <Field label="Visit type">
              <select className={field} value={visit.visitType ?? ''} onChange={(event) =>
                changeGroup('visitDetails', { visitType: (event.target.value || null) as typeof visit.visitType })}>
                <option value="">Select a visit type</option>
                {Object.entries(visitTypes).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
              </select>
            </Field>
            <ClinicalCataloguePicker accountId={accountId} category="ReasonForVisit" label="Reason for visit" single
              selected={visit.reasonSelection.option ? [visit.reasonSelection.option] : []}
              onOptionsChange={(options) => changeGroup('visitDetails', {
                reasonSelection: { option: options[0] ?? null, otherText: options.length ? null : visit.reasonSelection.otherText },
              })}
              otherText={visit.reasonSelection.otherText} maxLength={500}
              onOtherChange={(otherText) => changeGroup('visitDetails', {
                reasonSelection: { option: otherText?.trim() ? null : visit.reasonSelection.option, otherText },
              })} />
            <ClinicalCataloguePicker accountId={accountId} category="Symptoms" label="Symptoms"
              selected={visit.symptomSelection.options}
              onOptionsChange={(options) => changeGroup('visitDetails', { symptomSelection: { ...visit.symptomSelection, options } })}
              otherText={visit.symptomSelection.otherText} maxLength={2000}
              onOtherChange={(otherText) => changeGroup('visitDetails', { symptomSelection: { ...visit.symptomSelection, otherText } })} />
            <Field label="Symptom duration in days (optional)">
              <input className={field} type="number" min={0} step={1} value={visit.durationInDays ?? ''}
                onChange={(event) => changeGroup('visitDetails', {
                  durationInDays: event.target.value ? event.target.valueAsNumber : null,
                })} />
            </Field>
            <Field label="Symptom onset (optional)">
              <input className={field} type="date" value={visit.symptomOnset ?? ''}
                onChange={(event) => changeGroup('visitDetails', { symptomOnset: event.target.value || null })} />
            </Field>
          </div>
        )}
        {step === 1 && (
          <div className="grid gap-4">
            <ClinicalCataloguePicker accountId={accountId} category="MedicalHistory" label="Medical history or chronic conditions"
              selected={clinical.medicalHistorySelection.options}
              onOptionsChange={(options) => changeGroup('clinicalContext', {
                medicalHistorySelection: { ...clinical.medicalHistorySelection, options },
              })}
              otherText={clinical.medicalHistorySelection.otherText} maxLength={2000}
              onOtherChange={(otherText) => changeGroup('clinicalContext', {
                medicalHistorySelection: { ...clinical.medicalHistorySelection, otherText },
              })} />
            <ClinicalCataloguePicker accountId={accountId} category="CurrentMedications" label="Current medications"
              selected={clinical.currentMedicationSelection.options}
              onOptionsChange={(options) => changeGroup('clinicalContext', {
                currentMedicationSelection: { ...clinical.currentMedicationSelection, options },
              })}
              otherText={clinical.currentMedicationSelection.otherText} maxLength={2000}
              onOtherChange={(otherText) => changeGroup('clinicalContext', {
                currentMedicationSelection: { ...clinical.currentMedicationSelection, otherText },
              })} />
            <Field label="Allergy status (optional)">
              <select className={field} value={clinical.allergyReport.status ?? ''} onChange={(event) =>
                changeGroup('clinicalContext', {
                  allergyReport: { status: (event.target.value || null) as AllergyStatus | null, options: [], otherText: null },
                })}>
                <option value="">Unanswered</option>
                {Object.entries(allergyStatuses).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
              </select>
            </Field>
            {clinical.allergyReport.status === 'Reported' &&
              <ClinicalCataloguePicker accountId={accountId} category="Allergies" label="Allergies"
                selected={clinical.allergyReport.options}
                onOptionsChange={(options) => changeGroup('clinicalContext', { allergyReport: { ...clinical.allergyReport, options } })}
                otherText={clinical.allergyReport.otherText} maxLength={1000}
                onOtherChange={(otherText) => changeGroup('clinicalContext', { allergyReport: { ...clinical.allergyReport, otherText } })} />}
            <Field label="Are you currently pregnant? (optional)">
              <select className={field} value={clinical.pregnancyStatus ?? ''} onChange={(event) =>
                changeGroup('clinicalContext', { pregnancyStatus: (event.target.value || null) as PregnancyStatus | null })}>
                <option value="">Leave unanswered</option>
                {Object.entries(pregnancyStatuses).map(([value, label]) => <option key={value} value={value}>{label}</option>)}
              </select>
            </Field>
          </div>
        )}
        {step === 2 && (
          <div className="grid gap-4">
            <Field label="Earliest date">
              <input className={field} type="date" value={preferences.earliestDate ?? ''}
                onChange={(event) => changeGroup('appointmentPreferences', { earliestDate: event.target.value || null })} />
            </Field>
            <Field label="Latest date (optional)">
              <input className={field} type="date" value={preferences.latestDate ?? ''}
                onChange={(event) => changeGroup('appointmentPreferences', { latestDate: event.target.value || null })} />
            </Field>
            <Field label="Preferred time of day">
              <select className={field} value={preferences.preferredTimeOfDay} onChange={(event) =>
                changeGroup('appointmentPreferences', { preferredTimeOfDay: event.target.value as typeof preferences.preferredTimeOfDay })}>
                {preferredTimes.map((time) => <option key={time}>{time}</option>)}
              </select>
            </Field>
            {optionsPending && <p role="status">Loading facilities…</p>}
            {optionsFailed && (
              <div>
                <p role="alert">Facilities could not be loaded.</p>
                <button className={secondaryButton} type="button" onClick={retryOptions}>Retry choices</button>
              </div>
            )}
            {options?.facilities.length === 0 && <p role="status">No facilities are available.</p>}
            <Field label="Facility (required to submit)">
              <select className={field} value={preferredFacilityId ?? ''} disabled={optionsPending || optionsFailed}
                onChange={(event) => changeGroup('appointmentPreferences', {
                  preferredFacilityId: event.target.value || null, preferredDoctorId: null,
                })}>
                <option value="">Select facility</option>
                {preferredFacilityId && !options?.facilities.some((facility) => facility.id === preferredFacilityId) &&
                  <option value={preferredFacilityId}>Previously selected facility</option>}
                {options?.facilities.map((facility) => <option key={facility.id} value={facility.id}>{facility.name}</option>)}
              </select>
            </Field>
            {requiresDoctor && <>
              <Field label="Department (required to submit)">
                <select className={field} value={department ?? ''} onChange={(event) => changeGroup('appointmentPreferences', {
                  department: event.target.value || null, preferredDoctorId: null,
                })}>
                  <option value="">Select department</option>
                  {departments.map((name) => <option key={name}>{name}</option>)}
                </select>
              </Field>
              <Field label="Preferred doctor (required to submit)">
                <select className={field} value={selectedDoctor?.id ?? ''} disabled={!hasDoctorFilters || !availableDoctors?.length}
                  onChange={(event) => changeGroup('appointmentPreferences', { preferredDoctorId: event.target.value || null })}>
                  <option value="">Select a doctor</option>
                  {availableDoctors?.map((doctor) =>
                    <option key={doctor.id} value={doctor.id}>{doctor.firstName} {doctor.lastName}</option>)}
                </select>
              </Field>
              {hasDoctorFilters && doctors.isPending && <p role="status">Loading matching doctors…</p>}
              {hasDoctorFilters && doctors.isError && <div role="alert">
                <p>Matching doctors could not be loaded.</p>
                <button className={secondaryButton} type="button" onClick={() => void doctors.refetch()}>Retry doctors</button>
              </div>}
              {availableDoctors?.length === 0 && <p role="status">No doctors match this facility and department.</p>}
              {preferredDoctorId && !selectedDoctor && <div>
                <p role="status">Your previous doctor choice could not be verified.</p>
                <button className={secondaryButton} type="button" onClick={() => changeGroup('appointmentPreferences', { preferredDoctorId: null })}>
                  Clear previous doctor
                </button>
              </div>}
            </>}
          </div>
        )}
        {review && (
          <div className="grid gap-4">
            <dl className="grid gap-4 text-sm sm:grid-cols-2 [&_dt]:font-semibold [&_dd]:mt-1 [&_dd]:wrap-anywhere [&_dd]:text-muted">
              <div><dt>Visit type</dt><dd>{visit.visitType ? visitTypes[visit.visitType] : 'Not selected'}</dd></div>
              <div><dt>Reason for visit</dt><dd>{visit.reasonSelection.option?.name ?? (visit.reasonSelection.otherText || 'Not provided')}</dd></div>
              <div><dt>Symptoms</dt><dd>{selectionText(visit.symptomSelection)}</dd></div>
              <div><dt>Symptom duration</dt><dd>{visit.durationInDays == null ? 'Not provided' : visit.durationInDays + ' days'}</dd></div>
              <div><dt>Symptom onset</dt><dd>{visit.symptomOnset ?? 'Not provided'}</dd></div>
              <div><dt>Medical history</dt><dd>{selectionText(clinical.medicalHistorySelection)}</dd></div>
              <div><dt>Current medications</dt><dd>{selectionText(clinical.currentMedicationSelection)}</dd></div>
              <div><dt>Allergies</dt><dd>{allergyText(clinical.allergyReport)}</dd></div>
              <div><dt>Pregnancy status</dt><dd>{clinical.pregnancyStatus ? pregnancyStatuses[clinical.pregnancyStatus] : 'Unanswered'}</dd></div>
              <div><dt>Earliest date</dt><dd>{preferences.earliestDate ?? 'Not selected'}</dd></div>
              <div><dt>Latest date</dt><dd>{preferences.latestDate ?? 'Not selected'}</dd></div>
              <div><dt>Time of day</dt><dd>{preferences.preferredTimeOfDay}</dd></div>
              <div><dt>Facility</dt><dd>{options?.facilities.find((option) => option.id === preferences.preferredFacilityId)?.name ??
                (preferences.preferredFacilityId ? 'Previously selected preference' : 'No preference')}</dd></div>
              {requiresDoctor && <>
                <div><dt>Department</dt><dd>{department ?? 'Not selected'}</dd></div>
                <div><dt>Preferred doctor</dt><dd>{selectedDoctor ? selectedDoctor.firstName + ' ' + selectedDoctor.lastName :
                  preferredDoctorId ? 'Previously selected doctor' : 'Not selected'}</dd></div>
              </>}
            </dl>
            <label className="flex min-h-11 items-baseline gap-2"><input className="size-4 shrink-0 accent-brand" type="checkbox" checked={draft.triageConsentGranted} onChange={(event) =>
              setDraft((current) => ({ ...current, triageConsentGranted: event.target.checked }))} /> I consent to automated triage.</label>
            <label className="flex min-h-11 items-baseline gap-2"><input className="size-4 shrink-0 accent-brand" type="checkbox" checked={accuracyConfirmed}
              onChange={(event) => setAccuracyConfirmed(event.target.checked)} /> I confirm that this information is accurate.</label>
          </div>
        )}
      </fieldset>

      <div className="flex flex-wrap items-center gap-2">
        {step > 0 && <button className={secondaryButton} type="button" disabled={busy !== null} onClick={() => setStep(step - 1)}>Previous</button>}
        <button className={secondaryButton} type="button" disabled={busy !== null} onClick={() => write('draft')}>
          {busy === 'draft' ? 'Saving draft…' : 'Save draft'}
        </button>
        <button type="submit" className={primaryButton} disabled={busy !== null}>
          {review ? busy === 'submit' ? 'Submitting…' : 'Submit request' : 'Next'}
        </button>
      </div>
    </form>
  )
}
