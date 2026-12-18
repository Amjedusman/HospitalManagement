# Patient Portal DDD Domain Model

The model describes the approved boundaries and business concepts within a single bounded context. Capability folders organize one domain. Consult the [decision record](Architecture_Decisions.md) for approvals and open questions, the [Domain guidelines](Domain_Layer_Architecture_Guidelines.md) for implementation conventions, and [Project So Far](../implementation/Project_So_Far.md) for verified implementation.

## 1. Consistency boundaries and behavior

Aggregate Roots own and guard their invariants. Owned entities and value objects change through root methods. Each value object validates its own construction. For example, Patient replaces a validated PatientDemographics through UpdateDemographics. Use identifier references between aggregates. Application Services coordinate cross-aggregate use cases and technical dependencies.

## 2. Account identity and roles

**UserAccount is an Aggregate Root.** It owns login identity and the account lifecycle, including the account email, password hash, role, and active status. It supports controlled creation, email change, password-hash update, activation, and deactivation. Password hashing is performed outside Domain, and Domain receives the hash.

Patient, Doctor, Nurse, StaffMember, and Administrator have their own profile identities and reference UserAccount through UserAccountId. The association uses identifiers and composition. These five roles can authenticate through the existing JWT and rotating refresh-token flow. A linked account ID alone grants no access to patient data. Established-patient eligibility is a separate business requirement.

The current [UserAccount source](../../backend/src/HospitalManagement.Domain/UserAccounts/Aggregates/UserAccount.cs) already lives under UserAccounts/Aggregates and has dedicated persistence. Its non-root comment predates the approval. This documentation reconciliation leaves the source, persistence, and account behavior as they are.

## 3. Email semantics

Keep the concepts distinct:

- `UserAccount.Email`: login/account email.
- `Patient.ContactInformation.Email`: preferred email for healthcare communication.

They may initially be the same value at registration, but should not be assumed to be permanently synchronized.

Do not automatically update one whenever the other changes. If both need to change in one workflow, it should be an explicit Application use case that invokes each domain behaviour and handles any verification/security policy.

---

## 4. Patient model

### `Patient` — Aggregate Root

Remove these properties from the previous model:

- `PatientNumber`
- `PatientPortalStatus`

Add:

- `UserAccountId : Guid`

Retain relevant patient-domain concepts:

- Patient's own `Id` (Guid)
- Demographics
- ContactInformation
- EmergencyContact
- registration/update timestamps where applicable

Do not add an account status duplicate. `UserAccount.IsActive` represents account activation. Established-patient eligibility is a separate business policy and must not be assumed to be equivalent to account activation.

### Patient value objects

#### `PatientDemographics`

Potential fields from the agreed model:

- FirstName
- LastName
- DateOfBirth
- Gender only if requirement/domain policy confirms it is needed

Rules:

- Names are not blank.
- Date of birth is not in the future.
- Age is derived from date of birth, not stored as a second mutable field.
- The VO owns its validation and construction.
- The Patient aggregate controls updating/replacing it.

Behaviour entry point on Patient:

- `UpdateDemographics(...)`

#### `ContactInformation`

Fields may include:

- Email (healthcare contact email, distinct from account email)
- PhoneNumber
- Address

Rules:

- Validate email.
- Validate phone.
- Validate address according to the agreed requirements.

Patient aggregate behaviour:

- `UpdateContactInformation(...)`

#### `Address`

Fields:

- Street
- City
- State/region
- PostalCode
- Country

Validate values according to agreed policy. Avoid excessive restrictions that would reject legitimate international addresses.

#### `EmergencyContact`

Fields:

- Name
- Relationship
- PhoneNumber

Rules:

- Name and relationship are required as applicable.
- Phone number must be valid.

Patient aggregate behaviour:

- `UpdateEmergencyContact(...)`

### Patient ID

Patient generates its own Guid during creation, subject to controlled reconstitution for persistence.

---

## 5. HealthcareProfessionals

An optional abstract `HealthcareProfessional` base class may be used for Doctor and Nurse **only if it is justified by domain semantics and helps the model**.

Do not force inheritance. No generic shared Entity base class.

### Remove from the previous model

- `EmployeeNumber`
- `EmploymentStatus`

Current scope assumes HealthcareProfessionals are active. Do not add activation/deactivation, leave, termination, or employment-status behaviours unless the user changes the scope.

### Doctor

Doctor is an Aggregate Root.

- Has its own Guid ID.
- Has `UserAccountId`.
- Keep relevant name, specialties, qualifications and other approved properties.
- Has a required, trimmed `Department` of at most 100 characters. Existing registrations migrated with the legacy value `Unassigned` need an actual department assigned later. New registrations require an explicit department.
- Behaviours should manage specialties/qualifications if they are part of the model.
- Scheduling availability should not automatically be owned by Doctor if it belongs to Scheduling.
- Doctor suitability/assignment rules must be domain rules/policies, not arbitrary setters.

### Nurse

Nurse is an Aggregate Root.

- Has its own Guid ID.
- Has `UserAccountId`.
- Keep relevant name, nursing specialties/qualifications if approved.
- Behaviours manage owned data.
- Availability/scheduling should remain in the Scheduling model when appropriate.

### StaffMember

StaffMember is an Aggregate Root. Its domain role describes staff duties. The authentication role claim is StaffMember.

- Own Guid ID.
- `UserAccountId`.
- `StaffRole` is an enum:

```csharp
public enum StaffRole
{
    Receptionist,
    InsuranceVerifier,
    MedicalRecordsStaff,
    BillingStaff
}
```

Do not model StaffRole as a separate entity unless requirements later demand role assignment history/metadata.

Remove EmployeeNumber and EmploymentStatus from the current model.

Staff behaviours should be limited to meaningful domain operations and role-authorized actions. Do not make every staff member able to perform every administrative operation.

---

## 6. Administrator model

Administrator is an Aggregate Root with its own Guid and a reference to UserAccount through UserAccountId. It represents an administrative profile outside the HealthcareProfessionals module.

The current API permits an Administrator to register doctors, nurses, staff, other administrators, and patients. StaffMember can also register patients. These authorization rules describe the current application. Established-patient eligibility and future onboarding or self-registration remain separate decisions.

---

## 7. Identifier generation

Each aggregate or domain entity that has its own identity generates its Guid at creation.

- Use a creation factory/constructor pattern that ensures valid initial state.
- Do not have Application Services generate all IDs by default.
- Do not introduce a generic base class solely for ID generation.
- Keep IDs read-only to outside callers.
- Account for EF Core reconstitution later in Infrastructure without weakening normal domain construction.

---

## 8. Appointment Request and Appointment

Preserve the agreed distinction:

- `AppointmentRequest`: patient's request and its request/triage/proposal workflow.
- `Appointment`: confirmed scheduled booking.

Do not collapse them into one aggregate without explicit approval.

### AppointmentRequest responsibilities

It owns the request lifecycle and orchestrates:

- Draft changes
- Submission
- Validation outcome recording/state transitions
- Triage start/result recording
- A pending outcome when triage is unavailable. The current aggregate exposes PendingManualTriage and records a failure reason.
- Referral
- Proposal creation
- Proposal acceptance/rejection
- Recording the first request for another slot while preserving the original proposal
- Request cancellation where applicable

Value Objects such as VisitDetails, ClinicalContext, AppointmentPreferences, TriageConsent, and AppointmentProposal should validate their own values and be changed through AppointmentRequest behaviours.

Another-slot intent is available on an unbooked request with a pending or expired proposal. The timestamp makes the offer non-actionable without changing its original resource details or proposal lifecycle. An accepted or rejected proposal cannot be reopened through this operation.

Application Services coordinate use cases and external calls, but the aggregate protects its own lifecycle.

A persisted draft requires a reason and at least one symptom. The reason is exactly one catalogue selection or an Other description. Symptoms can contain selections, Other text, or both. `VisitDetails.VisitType` remains nullable in drafts and accepts `Consultation`, `FollowUp`, `Lab`, `Immunization`, or `Procedure`. Submission requires a recognized visit type, facility, and triage consent through `AppointmentRequest.Submit()`. Consultation, FollowUp, and Procedure also require a department and support an optional preferred doctor. Their proposals and appointments require an assigned doctor. Lab and Immunization discard those preferences on input. Accuracy confirmation remains a transient submission input.

`ClinicalContext` owns selected medical-history and medication entries, optional Other descriptions, the allergy report, and nullable `PregnancyStatus`. An allergy report marked `Reported` must include selections or Other text. `NoKnownAllergies`, `Unknown`, and unanswered prohibit both. Pregnancy supports `Pregnant`, `NotPregnant`, `Unsure`, and `PreferNotToSay`. An unanswered value is null and is never inferred. Neither the medication catalogue nor its selections change the existing Medication aggregate.

The appointment request owns immutable snapshots of each selected catalogue ID, canonical name, and display name. Catalogue edits do not rewrite saved names. Clinical Other text is retained in the request and excluded from the default future ML feature payload. Infrastructure stores visit and clinical selections in versioned JSONB columns. Pregnancy is a separate nullable column within the owned clinical mapping.

The approved booking check treats preferred dates as UTC calendar days. A date qualifies when its day overlaps the interval defined by the portal's lead time and maximum advance booking days. The time-of-day preference does not reserve or validate a slot. Successful business validation records `AwaitingTriage`, the existing status corresponding to the requirements' validated stage.

### Appointment responsibilities

It represents the scheduled booking and owns its confirmation and subsequent lifecycle. Each new appointment records its visit type. Consultation, FollowUp, and Procedure record an assigned doctor, while Lab and Immunization record a null doctor ID. Department is a request preference.

Its behaviours include approved operations such as:

- Confirm
- Reschedule
- Cancel
- Mark completed
- Mark no-show

Schedule and related value objects own their own validation. Appointment aggregate controls replacing/updating them.

Cross-aggregate scheduling/resource conflicts should be coordinated through an Application Service/domain service/policy, not by directly mutating unrelated aggregates.

Patient cancellation requires a confirmed appointment and is available through the instant 24 hours before its scheduled start. The Application service checks ownership and the cutoff and invokes the existing Appointment and Availability state transitions in one transaction. Cancellation releases the booked slots for the assigned resources, including any rounded tail. The appointment records the cancellation instant and reason.

Confirmation links one appointment to the originating request. The Application service commits the request response, confirmed appointment, and sent in-app notification in the same Unit of Work. Appointment occupancy reserves the selected interval.

---

## 9. Triage model and inference

.NET owns emergency evaluation and referral rules, urgency bands, workflow decisions, contributing factors, explanations, and persistence. FastAPI implements the scoring API. The .NET orchestration runs independently after submission commits. The [decision record](Architecture_Decisions.md) defines the boundary and the open policy questions.

- The existing TriageDecision enum contains Routine, Soon, and ReferToClinicalStaff. These are .NET workflow decisions. An urgency band is a separate concept. Emergency handling is an independent deterministic rule and can apply without a Python result.
- Policy `appointment-triage` version `2.0` records Routine, Soon, Urgent, or Emergency as the band. Routine and Soon move the request to `Triaged`. Urgent and Emergency use `ReferToClinicalStaff` and move the request to `Referred`. A deterministic emergency keeps its matched rule evidence and approved guidance. A score-based Emergency keeps its inference provenance and leaves emergency guidance unset.
- TriageAssessment links to AppointmentRequest by ID and owns the append-only TriageDecisionHistory. History includes successful decisions, blocked attempts, and failures. The latest successful decision and assessment time can remain unset when there has only been a blocked or failed attempt.
- AppointmentRequest owns applying the triage result and advancing the request. Inference failure leaves it pending and records the failure for retry or staff review. It never silently defaults to Routine or confirms an appointment. The existing MarkTriageUnavailable method records a reason and transitions to PendingManualTriage. Future orchestration must preserve approved behavior. Successful triage informs proposal and confirmation workflows, and the patient accepts a proposal before confirmation.
- Ordinary proposal creation uses a verified saved Routine, Soon, or Urgent band and an eligible request lifecycle. Urgent scheduling can complete in a proposal or clinical referral without rewriting its final assessment. Emergency is excluded. Arbitration uses scheduling locks before the aggregate can confirm a proposal.
- Task 2.2 adds a privacy-minimized clinical snapshot and evaluation evidence to history. Patient-facing responses use a separate contract. Deployment and schema verification are tracked in [Project So Far](../implementation/Project_So_Far.md).

## 10. Other modeled areas

The existing model also includes facilities, rooms, availability, resource requirements, clinical records, insurance verification, billing and payments, communication, notifications, reminders, medications and refill requests, patient documents, and portal settings. Preserve their existing aggregate boundaries and value objects. Their implementation status is recorded in [Project So Far](../implementation/Project_So_Far.md).
