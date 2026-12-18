# Hospital Management Project — Progress So Far

**Updated:** 2026-12-12

**Architecture:** Single bounded context using Clean Architecture and Domain-Driven Design (DDD)  
**Backend:** ASP.NET Core on .NET 10, EF Core, and PostgreSQL  
**Frontend:** React 19, TypeScript, and Vite

## Project status

The backend implements authentication and role-restricted registration for Patient, Doctor, Nurse, StaffMember, and Administrator. The frontend supports sign-in, sign-out, session restoration, and role-based navigation. The Patient dashboard links to self-service profile management and appointment requests. Appointment intake validates structured clinical inputs and advances successful submissions to `AwaitingTriage`.

Day 1 Tasks 1.1–1.3 are complete. Task 1.4 is implemented, and the developer confirmed autocomplete works. Task 2.1 provides standalone FastAPI inference. Task 2.2 adds .NET orchestration, audit persistence, and an owner-only retry operation. Live triage defaults to disabled. The [original requirements](../requirements/PatientPortalRequirement.md) describe business scope. The [approved architecture decisions](../architecture/Architecture_Decisions.md) govern design.

## Backend architecture

The [backend solution](../../backend/HospitalManagement.sln) contains four production projects. The project references define the dependency direction.

| Layer | Project references | Responsibility |
| --- | --- | --- |
| [Domain](../../backend/src/HospitalManagement.Domain/) | None | Models hospital concepts and enforces business invariants through aggregates, entities, value objects, and domain policies. |
| [Application](../../backend/src/HospitalManagement.Application/) | Domain | Defines use cases, request and response DTOs, service interfaces, and persistence and security contracts. |
| [Infrastructure](../../backend/src/HospitalManagement.Infrastructure/) | Application, Domain | Implements those contracts using EF Core, PostgreSQL, password hashing, and token generation. |
| [API](../../backend/src/HospitalManagement.API/) | Application, Infrastructure | Hosts HTTP controllers, authenticates requests, applies role policies, and wires the concrete dependencies. |

A registration request enters through a controller, which calls an Application service interface. The service builds Domain objects and saves them through Application repository and unit-of-work contracts. Infrastructure implements those contracts, and the API composition root supplies the implementations at startup. The React frontend accesses the backend through HTTP.

## Domain layer

The model uses aggregate methods and policy classes to govern business state changes. Entities within aggregates carry identity, and value objects represent concepts such as patient demographics, email, money, and scheduling details. Relationships between aggregates are typically expressed through identifiers. The Domain project has no project or framework package references.

| Area | Modeled concepts and behavior |
| --- | --- |
| Identity and people | `UserAccount`, `Patient`, `Administrator`, `Doctor`, `Nurse`, and `StaffMember`. Includes account activation, staff action policies, professional qualifications and specialties, and patient contact and demographic value objects. |
| Appointment requests and appointments | `AppointmentRequest` and `Appointment`. Includes visit details, clinical context, triage consent, preferences, proposals, schedules, and status transition rules. |
| Scheduling resources | `Facility`, `Room`, and `Availability`. Includes facility location and contact data, room requirements, availability periods, and a scheduling conflict policy. |
| Triage | `TriageAssessment` owns `TriageDecisionHistory`. The model contains emergency evaluation, emergency symptom rules, and a triage decision policy. |
| Clinical records | `ClinicalRecord` owns `ClinicalNote` entries and includes `VitalSigns` and record finalization rules. |
| Billing and payments | `Invoice` owns `InvoiceLineItem` entries. `Payment` owns `Refund` entries. The model includes `Money`, invoice balance rules, and payment amount rules. |
| Insurance | `InsurancePolicy` models coverage and owns `InsuranceVerification` entries. |
| Medications and refills | `Medication` models dosage and refill eligibility. `RefillRequest` models the refill workflow and valid status transitions. |
| Communication and documents | `MessageThread` owns `Message` entries and controls thread and message state. `PatientDocument` models document metadata and lifecycle. |
| Notifications and reminders | `Notification` and `Reminder` model delivery and scheduling state, respectively. |
| Portal configuration | `PortalSettings` owns branding, feature flags, and portal scheduling rules. |

The [UserAccount model](../../backend/src/HospitalManagement.Domain/UserAccounts/Aggregates/UserAccount.cs) still carries a non-root comment. The approved model defines `UserAccount` as an Aggregate Root. The current implementation uses dedicated account persistence and links patient and workforce profiles through `UserAccountId`. The [DDD model](../architecture/DDD_DomainModel.md) records the discrepancy without changing account behavior.

## Application layer

[Application features](../../backend/src/HospitalManagement.Application/Features/) currently cover authentication, registration, patient self-service profiles, and patient appointment requests through pre-triage validation. Each registration slice has a request DTO, a response DTO, a service interface, and a service implementation. The [Application abstractions](../../backend/src/HospitalManagement.Application/Abstractions/) define repository, unit-of-work, password hashing, JWT generation, and refresh-token contracts.

- **Registration.** `CreatePatientService`, `CreateDoctorService`, `CreateNurseService`, `CreateStaffMemberService`, and `CreateAdministratorService` create a `UserAccount` with the assigned role and a hashed password, save it, then construct and save the corresponding profile. Both writes run in one `IUnitOfWork` transaction. The response returns the new identifiers and profile details. Patient registration supports an optional address and emergency contact.
- **Patient profile.** `PatientProfileService` resolves the tracked Patient through `IPatientProfileRepository` using the authenticated account ID. It builds existing value objects, applies the aggregate's update methods, and saves through `IUnitOfWork`. The login email and healthcare contact email are separate.
- **Login.** `AuthService` looks up the account by email, checks that it is active, verifies the password, and issues a JWT access token and a refresh token. Each login creates a separate session identified by a token family.
- **Refresh.** The service validates the stored refresh-token record and the account, rotates the token under a transaction-scoped PostgreSQL lock for its family, and preserves the session ID in the new access token. It revokes the active family on reuse or when the account is inactive.
- **Logout.** `AuthService.LogoutAsync` resolves the session family from the cookie token, including a token that has already rotated, takes the same family lock as refresh, and revokes the active refresh tokens for that session.

The existing pattern for extending the backend is to add operations to the resource's controller, place the DTOs and use-case service in its Application feature, and implement any required persistence contracts in Infrastructure. For example, a future patient list would start at `PatientsController` and use a patient query service and a repository read operation.

## API layer

[Program.cs](../../backend/src/HospitalManagement.API/Program.cs) composes the layers, configures HTTPS redirection and credentialed CORS for origins listed in `Frontend:AllowedOrigins`, and sets up JWT bearer authentication and role-based authorization. It validates JWT issuer, audience, signature, and lifetime. For authenticated requests, it also checks the `sid` claim against an active refresh-token family in PostgreSQL, so access tokens from a revoked session are rejected before their own expiry. Development exposes OpenAPI at `/openapi/v1.json`, Scalar at `/scalar`, and Swagger UI at `/swagger`.

| Method and route | Access | Current behavior |
| --- | --- | --- |
| `POST /api/auth/login` | Anonymous with a trusted `Origin` | Verifies email and password, then returns access-token and user fields and sets the refresh cookie. |
| `POST /api/auth/refresh` | Anonymous with a trusted `Origin` | Reads the refresh cookie, rotates the token, and returns a new access token while replacing the cookie. |
| `POST /api/auth/logout` | Anonymous with a trusted `Origin` | Revokes the session family when the cookie identifies one, clears the cookie, and returns `204`. |
| `GET /api/auth/me` | Authenticated | Returns the account ID, email, and role from JWT claims. |
| `POST /api/patients` | `Administrator` or `StaffMember` | Registers a patient and returns `201`. |
| `GET /api/patients/me` | `Patient` | Reads the profile linked to the authenticated account. |
| `PUT /api/patients/me` | `Patient` | Replaces editable profile fields and returns the updated profile. |
| `POST /api/doctors` | `Administrator` | Registers a doctor with required `doctor.department` and returns `201` with the trimmed `department`. |
| `POST /api/nurses` | `Administrator` | Registers a nurse and returns `201`. |
| `POST /api/staff-members` | `Administrator` | Registers a staff member and returns `201`. |
| `POST /api/administrators` | `Administrator` | Registers an administrator and returns `201`. |
| `GET /api/administrators/admin-test` | `Administrator` | Checks administrator authorization. |

[AuthController](../../backend/src/HospitalManagement.API/Controllers/AuthController.cs) requires a configured origin on login, refresh, and logout. It sends the refresh token in `__Secure-HM.RefreshToken`, an `HttpOnly`, `Secure`, `SameSite=None` cookie scoped to `/api/auth`. Refresh and logout read the cookie directly. Login and refresh JSON contain access-token metadata and the account ID, email, and role.

Centralized ProblemDetails maps validation errors to `400`, duplicate account email to `409`, domain rule violations to `422`, and unexpected failures to sanitized `500` responses with server-side logging. The `Location` headers identify resource URLs whose matching `GET` actions are pending.

## Infrastructure layer

- [HospitalManagementDbContext](../../backend/src/HospitalManagement.Infrastructure/Persistence/Context/HospitalManagementDbContext.cs) uses EF Core with the Npgsql provider and loads entity configurations from the assembly. The mappings cover the modeled aggregates and refresh-token records, with owned types, value converters, relationships, and indexes as required by the model.
- [Dependency injection](../../backend/src/HospitalManagement.Infrastructure/DependencyInjection.cs) registers EF repositories for account and profile creation, account lookup, refresh-token persistence, and the EF implementation of `IUnitOfWork`. Registration repositories add records. `PatientProfileRepository` supports tracked lookup by `UserAccountId` for self-service. Broader care workflows still need dedicated repository operations.
- Passwords use ASP.NET Core Identity's password hasher. The JWT generator signs access tokens with HMAC-SHA256. The refresh-token generator creates opaque random credentials, and `RefreshTokens` persists SHA-256 hashes, family IDs, expiry, revocation, and replacement metadata. The repository supports hash lookups, conditional token revocation for rotation, family revocation, and active-session checks.

### Database migrations

| Migration | Change |
| --- | --- |
| `20261130124500_InitialPersistenceModel` | Created the initial PostgreSQL persistence model. |
| `20261201081836_MakeUserAccountEmailUnique` | Added a unique index for account email. |
| `20261201093103_MakePatientAddressNotRequired` | Made the patient address optional. |
| `20261203165939_AddRefreshTokens` | Added persisted refresh-token sessions, a unique token-hash index, and indexes for account and family lookups. |
| `20261208142000_WidenPatientContactAddress` | Changed the nullable `Patients.ContactAddress` column to PostgreSQL `text` so serialized addresses fit the existing domain limits. |
| `20261209120000_AddAppointmentRequestVisitType` | Adds nullable `AppointmentRequests.VisitDetails_VisitType` with no default or backfill. Apply manually. |
| `20261213122645_AddDoctorDepartment` | Adds required `Doctors.Department` as `varchar(100)`. Existing doctors receive `Unassigned` during migration. The column has no default. |

### Doctor department registration

New doctor registrations require an explicit department. The Doctor aggregate trims the value, rejects blank and overlength values, and reserves `Unassigned` for migrated records. The registration service returns the normalized value and retains account-first persistence with rollback in one transaction.

Applied `20261213122645_AddDoctorDepartment` to local Development PostgreSQL at `127.0.0.1:5432/HospitalManagementDB`. Verification confirmed the migration history entry, a non-null `varchar(100)` column with no default, and exact preservation of the four existing rows and their prior values. All four received `Unassigned` and still need their actual departments assigned.

From `backend`, the Release build and EF pending-model check passed. The non-PostgreSQL solution suite passed 124 tests. The three targeted PostgreSQL registration tests passed in an isolated database, covering the JSON response and database reload, invalid department rollback, and rollback after a doctor write fails.

The Administrator dashboard now provides the doctor registration form, including Department. To check a new registration manually, authenticate as an Administrator, submit a synthetic doctor, and open the Doctors directory and the account detail page. The response and both views should show the normalized department. The profile can also be checked in `"Doctors"` by its returned `doctorId`.

### Administrator and Staff Member user management

The dashboards reuse the five existing registration services and their role-specific payloads. The selected endpoint determines the account role, and account and profile creation remain part of the existing single Unit of Work transaction.

| API | Authorized roles | Behavior |
| --- | --- | --- |
| `POST /api/patients` | Administrator, Staff Member | Registers a patient |
| `POST /api/doctors`, `POST /api/nurses`, `POST /api/staff-members`, `POST /api/administrators` | Administrator | Registers the profile and account for the selected role |
| `GET /api/administrators/users` | Administrator | Lists accounts with optional role and literal case-insensitive name or email search, 25-account pages, and global counts |
| `GET /api/administrators/users/{userId}` | Administrator | Loads account and role-specific profile details by account ID |
| `GET /api/patients` | Administrator, Staff Member | Lists registered patients across staff accounts, with name or email search and pagination |

The directory includes accounts with missing profiles. For duplicate legacy profiles of the same role, it displays the matching profile with the lowest ID. Doctor Department and Staff Role are included where applicable. Only Administrator patient details include date of birth and phone number. The responses omit credentials, session data, and clinical data.

The Administrator overview at `/admin/dashboard` links to `/admin/users/patients`, `/admin/users/doctors`, `/admin/users/nurses`, `/admin/users/staff-members`, and `/admin/users/administrators`. Each category supports details at `/admin/users/{category}/{userId}`. All five forms are available at `/admin/register`. The Staff Member overview at `/staff/dashboard` links to `/staff/patients` and `/staff/patients/register`. Registration refreshes the relevant lists and counts.

The directory uses the existing schema. This feature requires no migration.

### Clinician facility assignments and patient appointment filters

`GET /api/administrators/facilities` returns ordered facility IDs and names for facilities with provisioned operating policies. The existing Administrator registration endpoints accept `doctor.facilityIds` or `nurse.facilityIds` and return the saved IDs. Existing provisioning locks protect validation and assignment creation inside the account and profile transaction. This operation creates no availability or appointment records.

Doctor registration and the Patient request editor use the shared fixed department options. The Patient-only request options endpoint returns facilities independently of visit type. `GET /api/appointment-requests/options/doctors?facilityId=…&department=…` returns only doctors assigned to that facility whose stored department matches. The request editor clears the selected doctor when either filter changes. Drafts can omit the filters. Submission requires both, and the owner-only detail response includes the stored department and resource labels.

Proposal discovery uses the stored constraints before reading availability. Confirmation revalidates them with the existing scheduling transaction and locks. Facility visit-type metadata is retained for provisioning compatibility and is no longer used for booking eligibility, including for legacy requests. Visit-specific durations, resource requirements, facility hours, availability, and conflict checks still apply. The Patient dashboard, sidebar, and login return navigation link the existing profile and appointment request routes.

Migration `20261214120000_AddAppointmentPreferenceDepartment` adds the nullable `AppointmentRequests.Preferences_Department` column without rewriting existing rows. The migration and snapshot were authored and source reviewed. Build, automated tests, EF model verification, database application, and browser verification remain pending.

For local verification, use two provisioned facilities, assigned clinicians in two departments, and synthetic Administrator and Patient accounts. Register a doctor and nurse at both sites, confirm their assignment rows and absence of new availability, then try empty, duplicate, and unknown facility IDs. Verify the shared department options, filtered doctor choices, and doctor reset when either filter changes. Save a partial draft, then submit with both fields and inspect the persisted preferences. Verify a matching proposal can be accepted even when the legacy visit-type metadata omits that visit type, and that closed hours or unavailable resources still block scheduling. Check the Patient dashboard, direct routes, login return location, and mobile keyboard navigation.

The backend Release build, frontend production build, and changed-file ESLint checks passed. Eight endpoint-authorization tests and five PostgreSQL directory and doctor-registration tests passed. HTTP checks against the isolated PostgreSQL database covered authentication, authorization, category filtering, global counts, details, and validation. Automated headless Edge checks covered all five category routes and registration forms, detail deep links and refresh, browser back and forward, Staff Member registration and cross-staff patient visibility, the unauthorized redirect, and table scrolling at a 390-pixel viewport. Developer checks for loading, empty and retry states and broader responsive coverage remain pending.

API startup expects `ConnectionStrings:HospitalManagementConnection`, `Jwt:Issuer`, `Jwt:Audience`, and `Jwt:SecretKey`. Configure `Frontend:AllowedOrigins` for deployment. In Development, the API defaults to `http://localhost:5173` when no origins are configured. The signing key must be at least 32 bytes. The configured token lifetimes are 15 minutes for access tokens and seven days for refresh tokens. The HTTPS launch profile uses `https://localhost:7021`, which matches [frontend/.env.example](../../frontend/.env.example). The allowed origins must include the frontend's actual scheme, host, and port for browser authentication to work.

## Frontend

[frontend/src](../../frontend/src/) is organized into app layouts, providers and routing, feature folders, a shared API client, and Sass styles. React Router handles public, login, protected, unauthorized, and not-found routes. The app registers TanStack Query and an authentication provider.

- **Login and navigation.** The login form submits email and password, shows submission and error states, and redirects to the originally requested route when available or to the signed-in user's dashboard. Route guards redirect unauthenticated users to login and role mismatches to `/unauthorized`.
- **Session handling.** The frontend holds the access token in memory and attaches it as a bearer token through Axios. It sends requests with credentials so the browser can handle the refresh cookie. Startup attempts to restore the session through `/api/auth/refresh`. A `401` from a protected API call can trigger a shared refresh request and one retry of the original call.
- **Logout.** The dashboard waits for an in-flight refresh, prevents new refresh attempts during logout, and calls `POST /api/auth/logout`. The frontend clears its local user and token state and navigates to `/login` even if the request fails. Server-side revocation and cookie clearing depend on the request succeeding.
- **API integration.** `VITE_API_BASE_URL` is required and validated as a URL. The shared client normalizes errors and defines endpoint paths for the current API. Administrator and Staff Member registration forms use the existing role-specific endpoints.

| Role | Dashboard route | Current UI |
| --- | --- | --- |
| Administrator | `/admin/dashboard` | Welcome page |
| Doctor | `/doctor/dashboard` | Welcome page |
| Nurse | `/nurse/dashboard` | Welcome page |
| Staff member | `/staff/dashboard` | Welcome page |
| Patient | `/patient/dashboard` | Links to the profile, appointment-request history, and new request wizard |

The dashboard's shared navigation points to `/dashboard`. The router currently defines only the role-specific dashboard paths, so that link reaches the not-found page.

## Day 1 Task 1.1 — Backend Foundation and Integration Audit

**Status:** Complete. Browser-level cookie and logout verification is pending.

The verification results below are historical. This documentation review used source inspection.

- Centralized ASP.NET Core ProblemDetails is wired for API failures. Existing domain exceptions inherit a common `DomainException` and map to `422`. Invalid input maps to `400`, duplicate account email to `409`, and unexpected errors return sanitized `500` responses and are logged.
- Live API checks against an isolated PostgreSQL instance verified JWT login, current user and role authorization for Patient, Doctor, Nurse, StaffMember, and Administrator. Refresh checks covered rotation, expiration, and replay revocation. Logout checks covered cookie clearing, family revocation, and five concurrent refresh/logout runs.
- The historical audit verified credentialed development CORS. Task 2.2 gives `PythonService:BaseUrl` a configured HTTP client. The checked-in value is blank.
- All four EF Core migrations present at the time applied in the isolated database. Task 1.1 required zero new migrations.
- `dotnet restore` passed. Release build passed with **0 warnings and 0 errors**. `dotnet test` passed the one existing placeholder test.
- Frontend production build and lint for changed files passed. Full frontend lint reports two existing errors in [AuthContext.tsx](../../frontend/src/features/auth/context/AuthContext.tsx). HTTP API checks covered the cookie headers and revocation. An actual browser cookie and logout session remains unverified.

## Day 1 Task 1.2 — Patient Profile Management

**Status:** Complete. The PostgreSQL, browser, build, and lint results below are historical.

- `GET /api/patients/me` and `PUT /api/patients/me` return demographics, healthcare contact information, optional address, and optional emergency contact. `PUT` replaces the editable fields. Omitting an optional object or sending `null` clears it. Successful responses use `200` and return `null` for missing optional sections.
- Both actions require the Patient role and derive ownership from the mapped JWT name-identifier claim. A missing profile returns `404`. Invalid input and authorization failures use ProblemDetails. The update rejects unknown properties, including supplied patient and account IDs.
- The Application Service reuses `UpdateDemographics`, `UpdateContactInformation`, `UpdateEmergencyContact`, and `RemoveEmergencyContact`. The repository resolves the tracked aggregate by `UserAccountId`. The address migration preserves existing JSON and changes only the column type. A downgrade requires serialized addresses to fit the former 1,000-character limit.
- The protected profile page uses the shared Axios client and account-scoped TanStack Query caching. It supports editing, Save, Cancel, validation feedback, retry, and success feedback. Scoped profile requests check the account before a refresh retry.
- Isolated PostgreSQL checks verified migration of existing profiles, two-patient isolation, role denials, missing records, invalid input with no partial writes, a Unicode address larger than the old limit, optional-field clearing, persistence, and unchanged login email.
- Chrome checks on the isolated app verified dashboard navigation, profile display, editing and save, persistence after reload, phone validation feedback, Cancel restoring saved values, account switching, and the missing-profile error and retry. Transient loading and saving indicators were not separately tested under throttled conditions.
- `dotnet restore` passed. The Release build passed with 0 warnings and 0 errors. `dotnet test` passed the existing single placeholder test. The frontend production build passed. Full frontend lint still reports the two existing errors in `AuthContext.tsx`.
- Profile change history remains deferred. Administrative access to another patient's profile is outside this task.

### Root URL role-based redirection

- The root route waits for authentication initialization. It redirects authenticated users to the existing dashboard for their role and preserves the public landing page for signed-out users. Unsupported roles go to the existing unauthorized page.
- The redirect replaces the root history entry. It uses the same role mapping as sign-in.
- Implementation is complete. Manual verification is pending. The browser must be able to reach the running frontend before root routing can take effect.

## Day 1 Task 1.3 — Patient Appointment Request Workflow

**Status:** Complete. The developer confirmed the workflow works. Detailed post-refactor regression coverage remains unconfirmed.

The Patient dashboard links to the history and wizard at `/patient/appointment-requests`. Patients can save, resume, and submit drafts, open details, and refresh the current status. The wizard uses the existing role guard, Axios client, and account-scoped TanStack Query data. It preserves fields between steps, shows grouped validation errors, and displays the server-issued reference after a save or submission.

All endpoints below are under `/api/appointment-requests`. The Application Service uses the mapped JWT account ID, checks the current account is active with the Patient role, and resolves the linked Patient. Every individual lookup is scoped to the resulting patient ID.

| Method and path | Success |
| --- | --- |
| `POST /drafts` | `201` with the saved draft, reference, and `Draft` status. |
| `PUT /{requestId}/draft` | `200` with the updated owned draft. |
| `POST /` | `201` with the submitted request and `AwaitingTriage`. |
| `POST /{requestId}/submit` | `200` with the same owned reference and `AwaitingTriage`. |
| `GET /me` | `200` with the patient's summaries, newest updated first. |
| `GET /{requestId}` and `GET /{requestId}/status` | `200` with owned details or reference, status, and timestamps. |
| `GET /options` | `200` with doctor and facility IDs and names. |

The Appointment Request Service reuses `IAuthRepository` and `IPatientProfileRepository`. The appointment request repository provides add, owned history and detail reads, and a tracked write lookup under a PostgreSQL transaction-scoped advisory lock. The read-only `IPortalSettingsRepository` loads the configured row. The preference repository supplies names and IDs without checking availability. The service uses `UpdateDraft`, `Submit`, `StartValidation`, and `RecordValidationOutcome(true)` and saves through `IUnitOfWork`.

Successful submission commits `Draft → Submitted → UnderValidation → AwaitingTriage`. Task 2.2 can start triage after the commit.

The four writes require the configured settings row and enabled online requests. Disabled writes return `403` with `appointment_requests_disabled`. Missing, invalid, or unresolved settings configuration returns `503` with `appointment_request_settings_unavailable`. Read endpoints remain available to eligible patients. Unauthorized access returns `401` or `403`, an absent or unowned request returns `404`, and attempting to write an owned request that is no longer a draft returns `409`.

Drafts require reason and symptoms. Submission adds a recognized string visit type, earliest date, consent, and transient accuracy confirmation. Optional latest dates are validated alongside earliest dates against the UTC booking interval. Well-formed inputs with validation errors receive field-keyed `400` ValidationProblemDetails. Invalid direct submissions create no row. Invalid draft submissions preserve the saved draft.

### Manual setup and verification

These steps describe the original Task 1.3 setup with triage disabled. For the current structured form, use the Task 1.4 migration and catalogue prerequisites below.

1. Apply `20261209120000_AddAppointmentRequestVisitType` manually in the local environment. The nullable column has no default or data backfill. Confirm older requests remain readable with an unset visit type.
2. Create the complete local PortalSettings row matching `AppointmentRequests:PortalSettingsId`. The current development GUID is `8f31a6d2-5c74-4b91-9e20-6a2d4f8b1c35`. Enable `OnlineAppointmentRequestsEnabled` and use known values for minimum lead time and maximum advance booking days. No settings are seeded automatically.
3. Use two active Patients with linked profiles, a non-Patient role, and an inactive Patient with a still-valid session. Verify draft save and resume, new and saved-draft submission, status after reload, ownership denials, and one successful concurrent submission per draft.
4. Check missing or disabled settings, grouped field errors, missing consent or accuracy confirmation, and UTC date boundaries. Check that invalid input produces no successful write. Exercise wizard navigation, pending submission controls, error messages, and retry in the browser.
5. Confirm a valid request ends at `AwaitingTriage` without triage timestamps, assessments, external inference calls, resource proposals, reservations, appointments, or notifications.

The Task 1.3 readability refactor replaces the controller execution and Application read-mapping callbacks with direct methods. The controller's Patient role guard is restored alongside the existing active-account and ownership checks. Authorization middleware can now reject a request before body validation. The feature-level options and result contracts retain their original placement and behavior.

At the end of Task 1.3, pregnancy, nurse and room preferences, required resources, durable accuracy confirmation, and structured clinical contradictions were deferred. Medication entries still used free text at that stage. Task 1.4 records the later clinical input changes.

## Day 1 Task 1.4 — Structured Appointment Request Inputs

**Status:** Implemented and source-reviewed. The developer confirmed autocomplete works. Broader browser and API regression coverage, builds, tests, and migration application in the target database remain unconfirmed.

- The existing create-draft, update-draft, direct-submit, and draft-submit routes now accept the complete structured form. They reject obsolete free-text properties. A valid update replaces all submitted values. Invalid draft updates and submissions preserve the persisted draft. The existing Patient role, active linked account, ownership checks, PortalSettings checks, UTC booking rules, advisory lock, Unit of Work, and pre-triage lifecycle remain in use.
- Reason for Visit accepts one catalogue item or an Other description. Symptoms, Medical History, Current Medications, and Allergies support multiple selections and Other text where allowed. Only a `Reported` allergy status accepts allergy selections or Other text. Pregnancy status is optional. The Application Service resolves catalogue IDs and groups validation errors before mutation. The wizard restores the saved form from detail responses.
- `GET /api/appointment-requests/catalogues?category=Symptoms&q=cough&page=1` returns an eligible Patient a page with `items`, `page`, and `hasMore`. Each item has an ID, display name, and optional description. History retains a derived reason label. The owned detail response includes pregnancy status, and the status response omits clinical fields.
- `20261210120000_StructureAppointmentClinicalInputs` adds the PostgreSQL catalogue table, two required version 1 JSONB snapshots, and nullable pregnancy. The catalogue enforces uniqueness by category and normalized canonical name. The snapshots preserve each selected item's ID, canonical name, and display name. This migration removes five superseded text columns and requires an empty appointment request table for both upgrade and downgrade. Target migration history and the empty-table precondition need manual confirmation.
- The current checkout has no catalogue seed fixture. Search returns active PostgreSQL catalogue entries when the target environment has populated them. Production catalogue content awaits clinical review.
- Pregnancy and Other text are outside the current FastAPI input contract. Submission commits at `AwaitingTriage` before any Task 2.2 processing.

With triage disabled, exercise searches and paging, all five Other fields, duplicates and wrong-category IDs, complete draft replacement and explicit clearing, all allergy states, optional pregnancy, renamed and inactive catalogue entries, owned and unowned reads, invalid and concurrent submissions, and the existing settings, consent, and booking-window rules. Check the reference and status in history and details after reloading. Confirm there is no inference, triage assessment, or reservation.

### Clinical catalogue autocomplete

Implemented the autocomplete for all five clinical catalogue fields. The picker searches as the patient types, uses the existing account-scoped catalogue API, and keeps selected choices visible as removable chips. The reason picker closes and clears its search after selection. The multi-select pickers keep their current search open. The existing form still owns selections, Other text, and allergy-status rules.

The developer confirmed that autocomplete works. Build, lint, and broader browser regression results remain unconfirmed.

## Day 2 Task 2.1 — Standalone Python ML Inference API

**Status:** Implemented in the standalone [FastAPI project](../../patient-triage-fastapi/README.md). All 23 Python tests passed, including exact score transport and synthetic Other input. A fresh loopback FastAPI process loaded the local artifact and served synthetic predictions.

FastAPI loads the fitted `RandomForestRegressor` pipeline at startup, checks the artifact metadata and scikit-learn version, validates inference requests, and converts input lists to the training representation before prediction. The local `artifacts/` directory contains `model_metadata.json`, `triage_random_forest.joblib`, and `triage_preprocessing.py`. The repository ignores the directory, so a fresh checkout needs the artifacts supplied separately.

| Endpoint | Purpose |
| --- | --- |
| `GET /health` | Reports process liveness. |
| `GET /ready` | Reports model readiness and returns `503` if the model is unavailable. |
| `GET /v1/models` | Returns model identity, target, contract version, and load status. |
| `POST /v1/triage/predict` | Validates and scores one request. Invalid input returns `422`, an unavailable model returns `503`, and an unexpected prediction failure returns `500`. |

The prediction request requires a UUID `request_id`, the literal `contract_version` value `"1.0"`, and `features`. The request and feature schemas reject extra fields.

| Features | Current constraints |
| --- | --- |
| `age`, `symptom_duration_days` | Required integers in the inclusive ranges 0–120 and 0–36,500, respectively. |
| `reason_for_visit_code`, `allergy_status` | Required arrays with exactly one code each. The model receives each as a scalar. |
| `symptom_codes`, `chronic_conditions`, `current_medications`, `allergies` | Arrays with limits of 50, 50, 100, and 50 codes, respectively. Omitted or null values become empty arrays. |
| `visit_type` | Required scalar code. |

Visit type and allergy status use bounded identifier strings. Selection fields accept nonblank canonical values or fixture Other text within the corresponding portal field limits. The schema accepts unseen strings. The fitted model only encodes exact known tokens and cannot interpret arbitrary text. A genuinely empty list retains its fitted missing-value feature. Semicolons inside a selection cannot create additional fitted tokens.

The success response echoes `request_id` and returns `urgency_score`, `model_id`, `model_version`, `inference_status`, and `latency_ms`. The current model is `patient-triage-rf` version `1.0.0`, and the success status is `success`. FastAPI returns the original finite score in the inclusive range 0–100. An invalid model score returns `500 INFERENCE_FAILED`.

The model was trained on synthetic educational data. Local metadata names `patient_triage_synthetic_dataset.csv` and records 9,600 training and 2,400 test records. The reported prediction demonstrates that the API and model executed in the developer's environment. Clinical validity, safety, and generalization to real patients remain unestablished.

## Day 2 Task 2.2 — .NET and FastAPI Integration

**Status:** Implemented with live triage disabled by default. The direct-input integration was verified against the real FastAPI artifact and a disposable PostgreSQL portal database through a persisted proposal and the owner-only status API. Controlled outputs were verified separately in the existing test projects.

**Historical automated verification.** Before Task 2.2A, the .NET Release build succeeded and all 26 tests passed, including 25 triage tests. Those results apply to the Task 2.2 implementation. The build emitted NuGet warnings `NU1903` and `NU1510` and VS Code project-data cache warnings from the sandbox.

- Both submission routes commit at `AwaitingTriage` before the API starts one inline attempt in a fresh DI scope. Patients can use `POST /api/appointment-requests/{requestId}/triage` for an eligible request they own. Client cancellation or shutdown can leave a committed request eligible for retry. Inline dispatch provides no delivery guarantee across a process stop. The public status provides a processing message while pending and approved guidance for deterministic emergency referrals.
- The Application service builds the nine features from persisted values, including canonical catalogue names and Other text in Development synthetic fixtures. It derives age from the patient's birthday and renders the defined enums as snake-case codes. Infrastructure checks `GET /v1/models` before posting to `/v1/triage/predict`. A fresh UUID identifies each inference. The client validates the correlation, score, latency, success status, and model metadata. The audit records `direct-selection-v1` for current attempts and retains historical evidence.
- Deterministic emergency rules match exact persisted symptom catalogue IDs and skip Python. Symptom Other text requires clinical review even when catalogue selections are present. Catalogue matching cannot evaluate free-text-only emergency symptoms. Any unsupported Other text, unmapped value, missing required input, or invalid clinical configuration blocks automatic inference and leaves the request pending. Transient failures can be explicitly retried. Unchanged clinical blockers avoid repeat prediction calls.
- The [approved integration decisions](../architecture/Architecture_Decisions.md) record the current four-band policy from Task 2.2B.
- `20261211120000_PersistTriageAttempts` extends the existing assessment and owned history. Attempts retain sequence, outcome, evaluation time, policy and mapping versions, reviewed model evidence, inference contract and correlation, eligible de-identified inputs, and applicable inference or emergency data. PostgreSQL `xmin`, the existing advisory lock, and the latest history sequence guard both emergency and model-based commits. The migration requires resolution of any legacy duplicate assessments, and a downgrade stops if recorded attempts would be lost.

**Configuration.** Set `PythonService:BaseUrl` and `PythonService:TimeoutSeconds` externally. The checked-in default is disabled. Development synthetic testing uses configured model identity and a synthetic emergency rule. The operator mapping tables and mapping revision are no longer runtime requirements. Live activation still requires appropriate clinical and deployment approval.

### Local synthetic integration

Set these values as process-scoped environment variables in the API's PowerShell terminal. Replace colons with double underscores. For example, `Triage:EmergencyRules:0:CatalogueId` becomes `Triage__EmergencyRules__0__CatalogueId`. Array entries use zero-based indexes. Keep the configuration out of tracked defaults. Run FastAPI from `patient-triage-fastapi` with `./.venv/Scripts/python.exe -m uvicorn app.main:app --host 127.0.0.1 --port 18032` and check `/health`, `/ready`, and `/v1/models` on that same port.

| Configuration keys | Local requirement |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT`, `Triage:Enabled`, `Triage:SyntheticFixture` | Use `Development`, `true`, and `true` for the synthetic run. |
| `PythonService:BaseUrl`, `PythonService:TimeoutSeconds` | The isolated run used `http://127.0.0.1:18032` and inherited the five-second timeout. Use the actual reachable URL for the standalone service. |
| `Triage:ModelId`, `Triage:ModelVersion`, `Triage:ModelCompatibilityEvidence` | Expected identity is required. Verify `patient-triage-rf`, `1.0.0`, contract `1.0`, and target `urgency_score` against running metadata. Compatibility evidence can be recorded when supplied. |
| `Triage:EmergencyPolicyVersion`, `Triage:EmergencyGuidance`, `Triage:EmergencyRules:<index>:CatalogueId`, `Triage:EmergencyRules:<index>:RuleId` | Required, including at least one synthetic rule. Use a symptom UUID from the disposable catalogue, a reviewed synthetic rule ID, and reviewed fixture wording. The synthetic guidance is withheld from patients. |
| `AppointmentProposals:LifetimeMinutes`, `AppointmentProposals:VisitTypes:<VisitType>:DurationMinutes`, `RequiresNurse`, `RequiresRoom` | Required to test proposal generation. Provide positive whole minutes and explicit booleans. Optional visit filters are `DoctorSpecialty`, `NurseSpecialty`, and `RoomType`. Nurse and room filters require the corresponding resource flag. Provision matching resources and a suitable slot. |
| `ConnectionStrings:HospitalManagementConnection` | Supply securely. Confirm the actual host, database name, and migration history for an explicitly disposable database before any writes or migrations. |

**Real-model verification.** Both disposable PostgreSQL 18 databases on loopback port 55432 were migrated through `20261213044705_ConfirmAppointmentProposal`. The portal run used `cap_triage_a9bd`. A disabled submission returned `AwaitingTriage` and the Submitted patient stage. A second synthetic patient received 404 when trying to retry it. The owner retry called real FastAPI and persisted one Soon attempt with score `39.24794862914865` and a fresh opaque correlation. The status API returned `ProposalSent` and the persisted actionable proposal. A second enabled submission carried unseen Other text as one selection, also returned Soon, and exposed a persisted proposal. Both requests had zero linked appointments.

**Automated verification.** `python.exe -m pytest -q` passed 23 tests. `dotnet build HospitalManagement.sln -c Release --no-restore` passed. The non-PostgreSQL solution run passed 114 tests, and the PostgreSQL filter passed 27 tests in `cap_triage_tests_a9bd`. The focused Release triage rerun passed 101 tests after adding a mismatched-correlation regression test. The frontend production build passed with `npm.cmd run build`. Existing package and analyzer warnings were reported.

**Failure and browser verification.** A synthetic request to an unreachable inference port persisted `PendingManualTriage` with `inference_network_error`. A deterministic synthetic emergency on the same setup persisted `Referred` with `emergency_catalogue_match` and withheld fixture guidance. Neither returned a proposal or created an appointment. Headless Edge signed in as the fixture owner, received HTTP 200 from the status API, and rendered the actionable proposal. Full frontend lint reported two existing errors in `AuthContext.tsx`. Scoped appointment-request lint passed.

**Unanswered allergy status.** The `direct-selection-v2` mapper sends the fitted `not_provided` category and an empty allergy list when the persisted status is null. Explicit statuses keep their existing values. The appointment API still requires the allergy report section, even when its status is unanswered. The Focused Release triage suite passed 103 tests, including JSON contract checks for null, Unknown and NoKnownAllergies.

The real-model rerun used a ready FastAPI instance at `http://127.0.0.1:8000` and the complete process-scoped synthetic configuration against `cap_triage_a9bd` on loopback port 55432. An unanswered synthetic submission was initially saved while disabled. After activation, owner retry persisted a Soon decision with score `39.07104307359309` and published a proposal. The audit recorded `not_provided` while the stored appointment allergy status stayed null. A separate Reported request also produced a Soon decision and proposal. Neither created an appointment. A separate unanswered request with FastAPI unreachable stayed in PendingManualTriage with `inference_network_error` and produced no proposal or appointment.

**Manual verification pending.** Time the active and terminal polling behavior and inspect the referral and pending browser states. Acceptance, rejection, and request-another-slot remain separate Task 3.3 checks.

### Normal Development browser run

The normal portal at `http://localhost:5173` and its Development API at `https://localhost:7021` were verified with synthetic records in the existing local `HospitalManagementDB` on port 5432. The database already had all 12 migrations through `20261213044705_ConfirmAppointmentProposal`. The API uses the ignored local `backend/src/HospitalManagement.API/appsettings.Development.json`, with `Triage:Enabled=true`, `Triage:SyntheticFixture=true`, model `patient-triage-rf` version `1.0.0`, and the existing synthetic emergency policy and wording tied to a dedicated synthetic symptom. `PythonService:BaseUrl` is `http://127.0.0.1:8000` and `PythonService:TimeoutSeconds` is 5. `AppointmentProposals` uses a 60-minute lifetime and a 45-minute Consultation requiring a nurse and Consultation room. The existing portal settings supply a 24-hour minimum lead time and 90-day booking window. A synthetic facility and its availability were provisioned through the existing scheduling service.

In a hidden Edge session, the seeded patient submitted a new request through the normal form. Submission returned HTTP 201, and the page rendered its persisted proposal. No triage retry occurred. The audit recorded real model score `39.13578196248199` from `patient-triage-rf` version `1.0.0`, a separate inference correlation UUID, and a Soon decision. The patient clicked Accept proposal and the UI rendered Confirmed appointment after HTTP 200. PostgreSQL recorded one assessment history entry, one confirmed appointment, and one in-app acknowledgement referencing it. Synthetic fixture mode was enabled throughout the run, and the ordinary submission used real inference.

Verification commands and results:

- `./.venv/Scripts/python.exe -m pytest -q` from the FastAPI project passed 23 tests.
- `dotnet build HospitalManagement.sln -c Release --no-restore` from `backend` passed with package and analyzer warnings.
- `dotnet test HospitalManagement.sln -c Release --no-build --filter "Category!=PostgreSQL"` passed 117 tests.
- `dotnet test tests/HospitalManagement.Scheduling.Tests/HospitalManagement.Scheduling.Tests.csproj -c Release --no-build --filter "Category=PostgreSQL"` passed 27 tests in a separate loopback test database. These tests covered preference ranking, non-reserving proposals, competing acceptances, and atomic confirmation and acknowledgement.
- `npm.cmd run build` from `frontend` passed.

Local synthetic account details and the seeded availability date are available in `%TEMP%/cap-normal-portal-demo.json`. The browser verification covered submission, proposal display, and acceptance. Timed polling and the separate rejection and another-slot browser actions remain manual checks.

**Developer verification checklist**

1. Use a disposable PostgreSQL environment with an existing migration baseline or a fresh database. Apply the pending migrations according to project procedure. Check retained legacy history IDs and sequences and confirm the catalogue prerequisites and PortalSettings are in place. Import the synthetic mapping into Development, seed its three catalogue IDs, and use a stub that advertises the fixture model at `/v1/models` and echoes the request UUID at `/v1/triage/predict`. Use synthetic patient records only.
2. Use both direct submission and draft submission. Verify one post-commit attempt each. Follow the Task 2.2B checks below for the current score policy and patient-facing status.
3. Check missing consent, a draft, a non-Patient account, and a different patient's request. Verify the applicable API denial and no inference or data changes. Submit symptom Other text, an unmapped ID from the catalogue, or an absent duration or allergy status. Verify pending status and no prediction payload, including on a retry with unchanged input.
4. Simulate unavailability, timeout, and an invalid response. Confirm pending status and an audit entry without a fabricated decision. Retry a transient failure after restoring stub availability and check that both entries remain. Cancel or interrupt dispatch after submission commits and confirm the saved request can still be retried.
5. Overlap attempts for one request and delay a response until a newer outcome is committed. Confirm only a current result appends history and updates status. Inspect the persisted audit and outbound payload for direct identifiers or Other text. Verify the submission, retry, and status responses expose no internal score or audit data.

The synthetic model and fixture establish no clinical validity. Exact real emergency mappings, approved guidance, and handling for free-text-only symptoms remain operational prerequisites.

## Day 2 Task 2.2A — Backend Triage Policy and Patient API Reconciliation

**Status.** Implemented and source-reviewed. Task 2.2B supersedes the version `1.1` score policy. The checks below describe the historical version `1.1` behavior.

- Policy `appointment-triage` version `1.1` records successful inference below 61 as a policy-blocked attempt and leaves the request in `PendingManualTriage` without a decision or band. Scores from 61 to 100 refer to clinical staff without a band. A policy-blocked retry makes another inference call only when the reviewed policy or mapping evidence, model or contract identity, or de-identified mapped input changes. Deterministic emergency evaluation still precedes inference.
- The owner-only status endpoint adds nullable `triageOutcome` and `emergencyGuidance` alongside the existing lifecycle `status` and `triageMessage`. An ordinary referral returns `ReferToClinicalStaff`. A verified deterministic emergency in the latest history entry returns `EmergencyReferral` and persisted guidance. Historical Routine and Soon decisions and their lifecycle state remain intact. The API withholds those outcomes and returns a generic message for `Triaged` requests.
- The existing `PersistTriageAttempts` schema supports the version `1.1` history. Task 2.2A added no migration.

**Developer verification checklist**

1. Use a disposable PostgreSQL database with the existing Task 2.2 migration and the synthetic mapping and inference fixture. Sign in as the request owner, a different patient, and a non-Patient account.
2. Submit requests and return synthetic scores just below 61, at 61, and at 100. Expect a pending request with a successful, policy-blocked audit below 61, and ordinary referrals at 61 and 100. Verify no decision or band below 61 and no model-based band for referrals.
3. Retry the blocked request with the same mapping, policy, model, and mapped input. Expect no new prediction call or history entry. In the disposable environment, change the reviewed mapping version and restart. Expect one new attempt on retry. Check that both entries remain in history and that a transient timeout still permits retry.
4. Check the status response for pending, ordinary referral, verified deterministic emergency, and a historical Routine or Soon record. Verify that only the deterministic match returns emergency guidance, the historical lifecycle remains `Triaged`, and every public response excludes internal scores, model metadata, snapshots, and reasons. Check that another patient receives `404` and the non-Patient role receives `403`.

## Day 2 Task 2.2B — Four-Band Triage Policy and Patient Status Contract

**Status.** Implemented and source-reviewed. Build, automated tests, PostgreSQL checks, and runtime verification have not been run for this task.

- Policy `appointment-triage` version `2.0` records Routine for `[0,30)`, Soon for `[30,61)`, Urgent for `[61,80)`, and Emergency for `[80,100]`. Routine and Soon become `Triaged`. Urgent and Emergency become `Referred`. The existing request version, advisory lock, and audit sequence still protect writes. A request blocked under version `1.1` can be explicitly retried. History remains append-only and reads never recalculate earlier bands.
- The owner-only status endpoint adds nullable `urgencyBand` and `patientStage`. It presents `AwaitingTriage` as `UnderTriage` when enabled and as `Submitted` otherwise. `UnderTriage` describes the queue stage. Only a pending, unexpired proposal is shown as available. Appointment confirmation requires a future read of a confirmed appointment.
- Deterministic emergency matches still bypass inference and return their approved persisted guidance. Score-based Emergency exposes its band with ordinary referral copy and null emergency guidance. Task 2.3 must cover both sources and display approved instructions to contact emergency services immediately. Add only the backend API or configuration support needed to supply approved score-based guidance in that task.
- Ordinary proposals require `Triaged` and an eligible Routine or Soon decision. The appointment lifecycle work is tracked under Day 3. Live triage defaults to disabled and still requires approved emergency policy and model compatibility.
- No new EF migration is required. The existing migration and snapshot map the band and provenance through the JSONB attempt and already support the decision values.

**Developer verification checklist**

1. From `backend`, run `dotnet build HospitalManagement.sln -c Release` and `dotnet test HospitalManagement.sln -c Release`. Confirm the boundary, invalid-score, retry, authorization, serialization, and EF snapshot tests.
2. On a disposable PostgreSQL database with the existing Task 2.2 migration, use the synthetic fixture. Submit one request for each band. Verify the expected decision and lifecycle, the recorded band and version, and one audit entry per accepted attempt. Verify that two concurrent attempts cannot overwrite the current result.
3. Retry an eligible version `1.1` blocked request. Verify the prior history remains intact and the new attempt records version `2.0`. Confirm unchanged blockers do not lead to duplicate attempts. Compare a score-based Emergency referral with a deterministic match while inference is unavailable. Verify only the deterministic match sends guidance and the public payload contains no score or audit metadata.
4. Check the owner, a different patient, and a non-Patient account. Verify the expected successful response, `404`, and `403`. Verify queue and pending stages, proposal expiry, and that an accepted proposal does not display confirmation. Confirm a referred request cannot use the ordinary proposal transition.

## Day 2 Task 2.3 — Patient Triage Experience

**Implementation.** The existing request detail route now presents the patient stage, all four urgency bands, referrals, and approved deterministic guidance. It keeps the visit, clinical context, and appointment preferences. The form fetches status from the backend after navigation, and the request history uses readable lifecycle labels with links to details.

- The frontend consumes `GET /api/appointment-requests/{requestId}/status` through the account-scoped Axios and TanStack Query flow. It polls every eight seconds during submission, validation, or an enabled triage queue stage. Polling pauses in background tabs and stops on errors, manual-review pending, and completed, terminal, or actionable states. Manual refresh checks status. The UI has no triage retry button because the status response has no verified retry-eligibility field.
- Deterministic emergency outcomes display verified persisted guidance when available. The backend withholds synthetic fixture wording in the status, submission, and retry responses. Score-based Emergency remains distinguishable and returns null guidance. **Exact score-based emergency wording remains blocked pending explicit clinical approval.**
- The status projection still requires a pending, unexpired proposal to show availability. It returns `AppointmentConfirmed` only for an owned accepted request with a persisted confirmed appointment linked to the same request and patient and a confirmation timestamp. This change adds a read-only query and no migration. The availability of qualifying appointment records in the developer's database remains unverified.

**Verification.** The frontend production build passed through `npm.cmd run build` after PowerShell blocked the `npm.ps1` launcher. TypeScript and Vite completed. Developer browser and application checks remain pending. No backend build, test, database, migration, or runtime commands were run for Task 2.3.

### Developer verification checklist

Use a disposable environment with the existing schema, an owner Patient account, a second Patient account, and a non-Patient account. Use supported synthetic or developer-prepared records for outcomes, proposals, and appointments. Use only formally approved deterministic guidance when verifying the public guidance text.

| Scenario and precondition | Action | Expected result |
| --- | --- | --- |
| Valid new request and resumable draft | Submit through both paths. | The existing detail route opens and makes a fresh status request. The visit and preferences remain visible. |
| Submitted or validating request, enabled queue, and disabled queue | Open each request. | Submission and validation display Submitted. An enabled queue displays Under Triage as awaiting review. A disabled queue displays Submitted. |
| Request pending manual review | Open details and select Refresh status. | Pending and its processing message are visible. Automatic polling stops. Refresh sends a status GET. |
| Verified Routine and Soon results | Open both requests. | The labels are distinct and copy gives no impression that a proposal already exists. |
| Verified Urgent and ordinary referral results | Open both requests. | Urgent and Referred to Clinical Staff use distinct titles and the approved referral copy. |
| Deterministic match with approved persisted text and a development fixture match | Open each emergency status. | The approved persisted text is shown for the verified record. Synthetic instructions stay hidden. |
| Score-based Emergency | Open the request. | Emergency and referral remain visible. The API guidance is null and the portal displays no clinical instruction. |
| Pending proposal before and at its expiry | Refresh before and after expiry. | Proposal Available appears only before expiry. No date or appointment is fabricated. |
| Accepted request with absent, mismatched, and qualifying confirmed appointment rows | Open each status as its owner. | Only a confirmed appointment with matching request and patient IDs and a confirmation timestamp produces Appointment Confirmed. |
| History with drafts, referrals, completed triage, and terminal requests | Open history and select each link. | Lifecycle labels match the list data and links lead to the correct details. |
| Enabled queue followed by pending, referral, actionable, or terminal state | Observe status requests, including in a background tab. | Status polls about every eight seconds in the foreground while eligible, pauses in the background, and stops at the next nonprogressing state. |
| Pending request with or without server-side retry eligibility | Inspect the page and use Refresh status repeatedly. | No clinical retry button or automatic retry POST appears. Refresh is disabled while a status request is in flight. |
| Slow or failing status endpoint | Open a request, simulate a transient failure, and retry the status check. | Loading and an actionable error appear. Retained status is identified as last known. A successful refresh restores current status. |
| Owner, different Patient, and non-Patient accounts | Request the same link with each account. | Only the owner sees the request. Denied status responses hide cached details. |
| Status request in flight during an account change | Sign out or switch accounts before completion. | The prior account's query is cancelled or discarded. Its data does not render in the new session. |
| Mobile and desktop layouts with keyboard and assistive technology | Navigate status, emergency, and refresh controls. | Labels remain readable without color, changes are announced, and controls remain usable. |

## Day 3 Task 3.1 revision — Rolling Availability and Urgency Arbitration

**Task and scope.** Administrator facility management and additive seeding replace the facility-hours scheduling gate. Task 3.2 uses exact common Availability rows and checks proposal priority. Task 3.3 retains owner-only actions and now books the protected rows with the appointment and acknowledgement.

**Implementation and source review.** The UTC seed spans the configured number of calendar dates starting today. It generates 16 half-hour slots per assigned doctor, assigned nurse, and active room per weekday, covering 08:30–12:00 and 13:00–17:30 UTC. Facility hours and overrides no longer govern proposal generation. Exact replays, overlapping historical intervals, and booked or blocked intervals are preserved.

`GET /api/administrators/facilities` lists all facilities. Facility detail and `doctors`, `nurses`, and `rooms` reads are available beneath the selected facility ID. `POST /api/administrators/facilities/{id}/availability/seed` returns the UTC date range, resource counts, and created and skipped slots. These routes require Administrator authorization.

Routine retains the configured duration and books all consecutive rows needed to cover it. Soon and Urgent use one row. Routine and Soon respect the preferred earliest date and try the preferred period first on each date. Urgent ignores both preferences and refers to clinical staff when a slot cannot be offered. Emergency bypasses scheduling and shows the 112 alert. Urgent outranks Soon, and Soon outranks Routine for competing valid offers during search and acceptance. Offers do not book resources. Confirmation associates every protected row with the Appointment.

Migrations `20261215120000_RemoveFacilityOperatingHours`, `20261215120100_AddAvailabilityDateAndGeneratedSlotUniqueness`, and `20261215120200_AddProposalGenerationDiagnostic` remove obsolete hours tables, backfill UTC dates and protect generated slot identities, and persist safe proposal outcomes. Existing appointments and historical availability are preserved. Development status diagnostics are allowlisted and owner-only.

**Verification.** Source changes and test cases have been prepared. Build, automated tests, model verification, application of migrations, and browser verification remain pending. The Task 3.1–3.3 entries below describe earlier implementations and historical verification results.

### Appointment submission timeout

A developer-reported submission exceeded the browser's 15-second limit and reached `ProposalSent` about 22 seconds after the request was saved. The API waits for post-commit triage and proposal generation before returning the submission response. The frontend now allows 75 seconds for new and existing-draft submissions. If either submission times out without an HTTP response, the form preserves the entered values, marks the signed-in patient's history for refetch, and links to Appointment Requests without retrying the write. The frontend source was reviewed. Build and browser verification are pending.

## Day 3 Task 3.1 — Scheduling and Resource Availability Foundation

**Status.** Implemented, source-reviewed, and test-verified. The developer reported successful restore, Release build, EF model snapshot check, and application of the scheduling migration. Codex independently ran the Release test binaries. All 85 non-PostgreSQL tests and all 11 PostgreSQL integration tests passed, with no failures or skips. The EF snapshot check reported no pending changes, and the full migration chain applied through `AddSchedulingFoundation` on a fresh, disposable PostgreSQL 18 instance. Codex ran the operator command twice with the same override and verified that exactly one row persisted. The developer's environment and the full manual checklist, including ambiguous commit fault injection, remain unverified.

- Application provides bounded lookup, concrete candidate validation, and transaction-bound appointment staging. It reuses the portal booking rule, clinician suitability rules, and half-open interval semantics. Facility policy and each required resource must cover the full visit. Candidates with an unsupported mandatory resource return a distinct failure. The existing request intake continues to validate UTC date preferences.
- Facilities have IANA time zones, recurring weekly intervals, supported visit types, and dated overrides. Doctor and nurse assignments are typed, and availability is scoped to the selected facility. A room uses its existing facility and active state. `Appointment` stores an optional nurse ID. Facilities can host concurrent visits using distinct patients and resources.
- Migration `20261212120000_AddSchedulingFoundation` adds operating policy and assignment tables, nullable facility zone, availability facility, and appointment nurse columns, and supporting keys and indexes. It preserves legacy rows. An unscoped clinician Available row gives no positive location coverage. Existing Booked and applicable Blocked rows still protect their periods.
- Guarded staging takes a shared facility policy lock and sorted PostgreSQL transaction locks for the patient and selected resources before fresh reads. EF verifies the exact staged appointment and current transaction at save and commit. A failed scheduling write clears tracking in its dedicated scope and retires that scope for writes. Future callers must stage and save through the existing Unit of Work. They must keep appointment and related workflow writes together in that transaction. HTTP, frontend, and triage contracts are unchanged.

### Operator provisioning

The one-shot command uses the deployment's existing configuration and database access. Use `ConnectionStrings__HospitalManagementConnection` or the project's configured secret source. Keep credentials outside the input file. The command starts no web listener and does not apply migrations. Provision existing facility, room, doctor, and nurse records by ID. An operator can configure a facility baseline, add assignments and periods, or add a dated override. Equivalent replay is a no-op. A conflicting definition, unsupported property such as assignment removal, invalid reference, or a closure that would invalidate an active appointment fails the batch. An omitted entry never deletes data.

The project and migration do not generate a scheduling JSON file. For a manual import, copy the example JSON below into a file you create, such as `%TEMP%\cap-scheduling.json`. Replace every sample ID with the corresponding existing record in your disposable target database and choose the facility's actual hours, assignments, and availability. The PostgreSQL automated tests create their own fixtures and do not need this file.

From `backend` in Command Prompt, change to the API project directory so the command can resolve both the Release DLL and the API's local configuration. If you already set `CAP_SCHEDULING_TEST_CONNECTION` for the same disposable target, set `ConnectionStrings__HospitalManagementConnection` to that value before the import.

```cmd
cd src\HospitalManagement.API
dotnet .\bin\Release\net10.0\HospitalManagement.API.dll scheduling import "%TEMP%\cap-scheduling.json"
```

Use facility-local minutes after midnight for weekly and dated hours. For example, 540 is 09:00 and 1440 is the exclusive end of the local date. Split overnight openings at local midnight. Dated overrides replace the entire local day. An empty interval array closes it. Availability timestamps need seconds and an explicit UTC offset or `Z`. Up to six fractional digits are accepted.

```json
{
  "facilities": [
    {
      "facilityId": "11111111-1111-1111-1111-111111111111",
      "timeZoneId": "Asia/Kolkata",
      "weeklyHours": [{ "day": "Tuesday", "startMinute": 480, "endMinute": 1080 }],
      "supportedVisitTypes": ["Consultation"],
      "overrides": [{ "date": "2027-01-26", "intervals": [] }],
      "doctorIds": ["22222222-2222-2222-2222-222222222222"],
      "nurseIds": ["33333333-3333-3333-3333-333333333333"],
      "availability": [
        { "resourceType": "Doctor", "resourceId": "22222222-2222-2222-2222-222222222222", "start": "2027-01-05T09:00:00+05:30", "end": "2027-01-05T12:00:00+05:30" },
        { "resourceType": "Nurse", "resourceId": "33333333-3333-3333-3333-333333333333", "start": "2027-01-05T09:00:00+05:30", "end": "2027-01-05T12:00:00+05:30" },
        { "resourceType": "Room", "resourceId": "44444444-4444-4444-4444-444444444444", "start": "2027-01-05T09:00:00+05:30", "end": "2027-01-05T12:00:00+05:30" }
      ]
    }
  ]
}
```

### Developer verification checklist

1. Use a disposable PostgreSQL database and the existing EF 10 CLI setup. From `backend`, migrate the database configured for the API and run the non-PostgreSQL suite.

   ```powershell
   dotnet restore HospitalManagement.sln
   dotnet build HospitalManagement.sln -c Release --no-restore
   dotnet ef migrations has-pending-model-changes --project src/HospitalManagement.Infrastructure --startup-project src/HospitalManagement.API --configuration Release --no-build
   dotnet ef database update 20261212120000_AddSchedulingFoundation --project src/HospitalManagement.Infrastructure --startup-project src/HospitalManagement.API --configuration Release --no-build
   dotnet test HospitalManagement.sln -c Release --no-build --filter "Category!=PostgreSQL"
   ```

   In the same Command Prompt window you use to run the PostgreSQL tests, replace the example connection values and set `CAP_SCHEDULING_TEST_CONNECTION` to the disposable database you migrated. This is a separate test setting. API configuration and user secrets do not populate it. The tests insert fixture records and leave them in that database.

   ```cmd
   set "CAP_SCHEDULING_TEST_CONNECTION=Host=localhost;Port=5432;Database=YOUR_DISPOSABLE_DB;Username=YOUR_DB_USER;Password=YOUR_DB_PASSWORD"
   dotnet test tests/HospitalManagement.Scheduling.Tests/HospitalManagement.Scheduling.Tests.csproj -c Release --no-build --filter "Category=PostgreSQL"
   ```

   Check the executed and skipped counts. When this variable is absent, xUnit skips the PostgreSQL suite even though the command exits successfully.

2. Review the schema before and after migration. Existing appointments and availability rows must remain intact. Confirm the new constraints and indexes, and that historical rows can retain null nurse or clinician facility values.
3. Import the sample after replacing IDs and dates. Replay it and compare persisted rows. Exact replay must add no rows. Try a bad reference, an offsetless timestamp, an explicit removal, a conflicting duplicate, and a mixed batch with one invalid item. Each failed batch must leave earlier records intact. Try closing a date containing an active appointment. The import must reject the closure. Confirm the command exits without a web listener. Confirm no scheduling HTTP route is available to anonymous, Patient, or workforce callers.
4. From the scheduling tests or a debugger using disposable fixture data, check a full opening, the exact closing boundary, a one-minute overrun, a holiday closure, a shortened override, and a visit crossing midnight. Use the New York spring-forward and fall-back cases in `FacilityTimeZoneTests` with fixed times. The visit must be covered over every instant. Different server and facility time zones must not change the result.
5. Check assigned and unassigned clinicians, an assignment without local availability, an inactive or wrong-facility room, and a required nurse or room without coverage. Check unsuitable specialty and facility visit type. Verify that missing equipment returns `UnsupportedRequiredResource`. Verify that a known booking conflict returns `ReservationConflict`. Check a gap in coverage, booked or blocked legacy data, an overlapping active patient appointment, and adjacent appointments. Scheduled and Confirmed block overlap. Cancelled, Completed, and NoShow do not.
6. Run concurrent guarded attempts in independent scopes. Hold the first after save and before commit. With a shared doctor, nurse, room, or patient, the second must wait and fail after a fresh read. With independent resources at one facility, both must succeed. If a resource becomes unavailable after the read-only lookup, guarded staging must reject the candidate and leave no partial appointment.
7. Save a staged fixture appointment and roll back. A fresh scope must not find the appointment by ID. Attempt another save from the retired scope and expect rejection. Try moving a staged appointment to a different EF transaction or changing its interval after validation. Both saves must fail. Retry after a known rollback only from a fresh scope and transaction.
8. To check ambiguous commit recovery, record the stable appointment ID before commit and interrupt the database connection around commit in a disposable setup. Treat the outcome as unknown. Once the original transaction has resolved, query by that ID in a fresh scope. If present, reconcile it as committed. If absent and rollback is established, a later authorized retry must re-run validation in a clean transaction. Do not automatically retry an unresolved commit.

**Limitations.** Availability can be guaranteed only for cooperating writers using the transaction protocol. The importer is additive. Equipment inventory, appointment confirmation, a schedule-management UI, and operator roles are outside Task 3.1.

### Visit-type scheduling and confirmation

The Development proposal policy previously covered only Consultation. For the other four types, triage could finish but proposal generation returned `proposal_policy_invalid` before discovering slots.

Merge this section into the local Development settings. The configuration binder reads JSON numbers and booleans as scalar text. Keep local connection strings and secrets in existing local settings.

```json
{
  "AppointmentProposals": {
    "LifetimeMinutes": 60,
    "VisitTypes": {
      "Consultation": { "DurationMinutes": 45, "RequiresDoctor": true, "RequiresNurse": true, "RequiresRoom": true, "RoomType": "Consultation" },
      "FollowUp": { "DurationMinutes": 30, "RequiresDoctor": true, "RequiresNurse": false, "RequiresRoom": true, "RoomType": "Consultation" },
      "Lab": { "DurationMinutes": 30, "RequiresDoctor": false, "RequiresNurse": false, "RequiresRoom": true, "RoomType": "Laboratory" },
      "Immunization": { "DurationMinutes": 30, "RequiresDoctor": false, "RequiresNurse": true, "RequiresRoom": true, "RoomType": "Treatment" },
      "Procedure": { "DurationMinutes": 60, "RequiresDoctor": true, "RequiresNurse": true, "RequiresRoom": true, "RoomType": "Procedure" }
    }
  }
}
```

Every submission requires a facility. Consultation, FollowUp, and Procedure require a department and allow a doctor preference. The wizard sends `preferredDoctorId: null` for **No preference**. A supplied preference must identify an active doctor assigned to that facility and department. Every proposal for those three visit types assigns an eligible doctor. Candidate search includes all eligible doctors in that department and ranks the preference under the existing date, time-period, and urgency rules. Lab and Immunization ignore those preferences. Provision active matching rooms at the selected facility, assign active clinicians where required, and seed matching availability through Administrator Facility Management or the existing scheduling import. Routine Consultation and Procedure need two contiguous 30-minute rows for each required resource. Soon and Urgent retain their 30-minute duration. Rooms with unsupported mandatory equipment are ineligible.

Before seeding, open Administrator Facility Management and verify that its room list contains active rows with the exact types in the policy. If a type is missing, provision a room at that facility in the Development data. A room fixture can use `new Room(facilityId, name, RoomType.Laboratory, capacity: 1)` with the corresponding enum for each type. The availability seed and scheduling import use existing rooms. Assign clinicians to the facility before seeding.

Migration `20261216120000_SupportDoctorOptionalAppointments` makes the appointment doctor ID nullable and adds a visit type column. New confirmations store their visit type. Doctorless offers and appointments use actual room and applicable nurse conflicts and locks. Their patient-facing details display **Not assigned**. The migration preserves existing rows and guards rollback while doctorless rows exist.

#### Changed files

| Area | Files and purpose |
| --- | --- |
| Domain | `VisitTypeResourceRule.cs` defines the doctor invariant. `AppointmentRequest.cs` enforces submission and proposal resources. `AppointmentProposal.cs` supports nullable doctor IDs in offers. `Appointment.cs` records the visit type and validates its doctor assignment. |
| Request and policy | `AppointmentRequestValidation.cs` checks facility and doctor requirements. `AppointmentRequestService.cs` reports invalid doctor preferences. `AppointmentProposalOptions.cs` binds the doctor flag. `AppointmentProposalPolicy.cs` validates configuration and applies the visit's preferences. |
| Scheduling and acceptance | `ProposalCandidateSearch.cs` searches assigned resources and starts from room availability for doctorless visits. `SchedulingCandidate.cs` and `SchedulingDiscovery.cs` carry nullable IDs. `SchedulingService.cs` validates actual resources. `ProposalArbitration.cs` compares actual shared IDs. `AppointmentProposalResponseService.cs` stores the visit type on confirmation. |
| Repository and persistence | `ISchedulingRepository.cs` and `SchedulingRepository.cs` update discovery, clinician eligibility, locking, and conflicts. `AppointmentPreferenceRepository.cs` filters assigned active doctors. `IAppointmentConfirmationRepository.cs` and `AppointmentConfirmationRepository.cs` project doctorless slots. `AppointmentConfiguration.cs`, the migration and designer, and `HospitalManagementDbContextModelSnapshot.cs` record the schema changes. |
| UI and settings | `AppointmentRequestForm.tsx` controls the wizard fields, lookup, validation, and payload. The ignored local `appsettings.Development.json` contains the policy above. |
| Regression coverage | `SchedulingTests.cs` covers appointment invariants. `AppointmentProposalResponseTests.cs` and `TriageTests.cs` update fixture requests. `VisitSchedulingPolicyTests.cs` covers policy and request validation. `PostgresDoctorOptionalSchedulingTests.cs` covers doctorless and Procedure scheduling, persistence, priority, and idempotency. `PostgresProposalTests.cs`, `PostgresConfirmationTests.cs`, and `PostgresSchedulingTests.cs` adapt existing PostgreSQL coverage. `ProposalJsonTests.cs` covers null doctor round trips. |
| Documentation | `Architecture.md` describes the scheduling flow, `Architecture_Decisions.md` records the policy, and `DDD_DomainModel.md` records the invariants. This section documents settings, provisioning, and developer checks. |

#### Request examples

Submit as the owning patient to `POST /api/appointment-requests`. Replace the facility ID with a provisioned facility and use an earliest date inside the booking window.

```json
{
  "visitDetails": {
    "reasonSelection": { "catalogueId": null, "otherText": "Synthetic laboratory request" },
    "symptomSelection": { "catalogueIds": [], "otherText": "Synthetic symptom" },
    "durationInDays": 1,
    "symptomOnset": null,
    "visitType": "Lab"
  },
  "clinicalContext": {
    "medicalHistorySelection": { "catalogueIds": [], "otherText": null },
    "currentMedicationSelection": { "catalogueIds": [], "otherText": null },
    "allergyReport": { "status": "NoKnownAllergies", "catalogueIds": [], "otherText": null },
    "pregnancyStatus": null
  },
  "appointmentPreferences": {
    "earliestDate": "2026-12-21",
    "latestDate": null,
    "preferredTimeOfDay": "Any",
    "preferredFacilityId": "11111111-1111-1111-1111-111111111111",
    "preferredDoctorId": null,
    "department": null
  },
  "triageConsentGranted": true,
  "accuracyConfirmed": true
}
```

**Immunization**

```json
{
  "visitDetails": {
    "reasonSelection": { "catalogueId": null, "otherText": "Synthetic immunization request" },
    "symptomSelection": { "catalogueIds": [], "otherText": "Synthetic symptom" },
    "durationInDays": 1,
    "symptomOnset": null,
    "visitType": "Immunization"
  },
  "clinicalContext": {
    "medicalHistorySelection": { "catalogueIds": [], "otherText": null },
    "currentMedicationSelection": { "catalogueIds": [], "otherText": null },
    "allergyReport": { "status": "NoKnownAllergies", "catalogueIds": [], "otherText": null },
    "pregnancyStatus": null
  },
  "appointmentPreferences": {
    "earliestDate": "2026-12-21",
    "latestDate": null,
    "preferredTimeOfDay": "Any",
    "preferredFacilityId": "11111111-1111-1111-1111-111111111111",
    "preferredDoctorId": null,
    "department": null
  },
  "triageConsentGranted": true,
  "accuracyConfirmed": true
}
```

#### Developer checks

1. Submit and accept an eligible request of each type. Compare the duration and assigned resources with the policy. Accept each doctorless proposal twice and confirm the same appointment ID is returned. Reload the status page and check for **Not assigned**.
2. Save an incomplete draft. Switch between doctor-based and doctorless visits. Check that doctor lookup stops for Lab and Immunization, both values are sent as null, and valid previous choices return when switching back. Change facility or department and check that the selected doctor clears.
3. Attempt each visit type without a facility. For the three doctor-based types, omit the department and expect a validation error. Select **No preference** with a valid facility and department and check that the payload sends `preferredDoctorId: null` and that an eligible doctor is assigned. Try an inactive doctor or one assigned to a different facility or department and expect a validation error.
4. Remove matching room or clinician availability in a disposable fixture. Check that the saved triage remains and the proposal is unavailable. Exercise overlapping offers sharing a room, offers in different rooms, and an attempt to confirm a slot already booked by another request.
5. For a failed request that still exists, sign in as its owner and call `POST /api/appointment-requests/{requestId}/triage` to reuse its saved assessment. Submit a new request if the original was removed.

Build, tests, migration application, and browser verification are pending developer execution.

## Day 3 Task 3.2 — Appointment Resource Proposal Generation

**Status.** Implemented, source-reviewed, and test-verified. Restore and Release build passed. EF reported no pending model changes. The first non-PostgreSQL run found that the owner status read did not load the stored triage assessment for `ProposalSent`. After extending that read, all 93 non-PostgreSQL tests and all 16 PostgreSQL tests passed with no failures or skips. The PostgreSQL suite ran against the isolated Task 3.1 database after confirming its migration. The developer manual checklist remains pending.

The existing triage dispatch calls the proposal service after the triage scope completes. Proposal generation uses a separate scope and transaction, resolves the patient from the authenticated account ID, and reuses the request lock. A repeat through the existing triage endpoint for a finalized request reads the persisted outcome without rerunning inference or adding history. The proposal service reuses an active proposal and preserves expired or terminal proposals. Its operational logs distinguish no suitable candidate, invalid configuration, validation problems, storage failures, and cancellation. Those internal outcomes stay out of the HTTP response.

Search uses facility openings, availability starts, and appointment or blocked and booked availability end boundaries. It uses one booking-window time snapshot per search, the existing TZDB evaluation, and the complete visit duration. Routine searches the preferred UTC start dates and ranks doctor and facility preferences before start time. Soon searches the portal booking window and ranks start time first. Remaining ties use stable resource IDs. There is no slot grid or time-of-day matching. Proposal generation creates no appointment or reservation. Availability may change before a later confirmation.

`AppointmentProposal.NurseId` is optional and is preserved by its existing lifecycle methods. The request still stores a single proposal using the existing EF JSON converter and `text` column. Existing JSON without the nurse field is expected to deserialize with a null nurse. New coverage exercises actual converter reads and writes. No relational change or migration was made.

### Operator configuration

Supply the approved values through the API's existing .NET configuration. Use `AppointmentProposals:LifetimeMinutes` and `AppointmentProposals:VisitTypes:<VisitType>`. Each enabled visit type needs `DurationMinutes`, `RequiresDoctor`, `RequiresNurse`, `RequiresRoom`, and `RoomType`. Set `DoctorSpecialty`, `NurseSpecialty`, and `RoomType` when applicable. Positive minute values and explicit booleans are required. Room type uses an existing `RoomType` name. Nurse specialty applies only to a required nurse, and room type applies only to a required room. There are no supplied defaults for duration, requirements, or lifetime. Expiry is capped at the proposed start.

### Developer verification

From `backend`, use normal API configuration for the EF snapshot command and point `CAP_SCHEDULING_TEST_CONNECTION` to an explicitly disposable PostgreSQL database already migrated through Task 3.1. The PostgreSQL suite skips its integration tests if that variable is absent.

```powershell
dotnet restore HospitalManagement.sln
dotnet build HospitalManagement.sln -c Release --no-restore
dotnet ef migrations has-pending-model-changes --project src/HospitalManagement.Infrastructure --startup-project src/HospitalManagement.API --configuration Release --no-build
dotnet test HospitalManagement.sln -c Release --no-build --filter "Category!=PostgreSQL"
dotnet test tests/HospitalManagement.Scheduling.Tests/HospitalManagement.Scheduling.Tests.csproj -c Release --no-build --filter "Category=PostgreSQL"
```

| Setup and action | Expected result |
| --- | --- |
| Use a disposable environment with known schedules, a supported visit-type policy, two Patient accounts, and the existing synthetic triage verification setup. Submit an eligible Routine and Soon request with the preferred doctor available later than an alternative. | Generation runs after triage commits. Routine prefers the matching resources within its preferred dates. Soon gets the earliest suitable start. The owner status keeps the recorded band and shows proposal availability. |
| Submit a Routine request with no latest preferred date. Use a matching interval after the first preferred day but within the portal booking window. | The interval is considered. Dates before the earliest preference are excluded. |
| Submit a referral, deterministic Emergency, score-based Emergency, or pending case. | No ordinary proposal. The existing patient-safe outcome remains in effect. |
| Configure a missing or malformed visit policy. Trigger eligible triage, correct the configuration, then POST the existing owner triage URL again. Inspect inference calls and history length. | The first outcome remains `Triaged`. The retry can generate a proposal without another inference call or history entry. Logs distinguish configuration failure from a search with no suitable candidate. |
| Check a dated closure, DST transition, wrong-facility clinician, an unavailable mandatory nurse or room, and an occupied patient interval. | Only slots with full coverage and eligible resources qualify. Required unsupported equipment prevents selection. |
| Repeat or concurrently call the triage URL for the same finalized request, then repeat after expiry. Try the same URL with a second Patient account and a workforce account. | Active proposal retries reuse the same proposal, and expired proposals remain unchanged. Another Patient receives `404` and workforce access is denied. |
| Inspect the persisted proposal and compare Appointment, Availability, and triage history before and after generation. Include an older proposal JSON value without `nurseId`. | The selected nurse survives reload. Legacy rows remain readable. There are no appointment inserts, availability mutations, or new triage history entries from proposal creation. |

Task 3.3 owns proposal acceptance, rejection, alternative slots, and actual reservation. Task 3.1's ambiguous commit fault-injection check remains pending.

## Day 3 Task 3.3 — Patient Proposal Response and Appointment Confirmation

**Backend verification.** Restore and Release build passed. EF reported no pending model changes. All 102 non-PostgreSQL tests and all 27 PostgreSQL tests passed with zero failures and skips in the final runs. The final integration run used the fresh, disposable PostgreSQL 18 database `cap_task33_83971b18` on a loopback-only instance. The Task 3.1 baseline was verified and the duplicate-link preflight found zero groups. EF applied `20261213044705_ConfirmAppointmentProposal` there, adding `AnotherSlotRequestedAt` and a unique index on non-null appointment-request links. The migration checks for duplicate links under a table lock and aborts if they are present. The normal development database was untouched.

**Development deployment.** After the disposable verification run, the developer authorized applying Task 3.3 to the configured local Development database `HospitalManagementDB`. Its Task 3.1 baseline was confirmed and the duplicate-link check found zero groups. EF applied `20261213044705_ConfirmAppointmentProposal`. The migration history, `AnotherSlotRequestedAt` column, and filtered unique appointment-request index were verified. No integration tests were run against this database.

**Workflow.** The existing Patient-only appointment request controller exposes `POST /api/appointment-requests/{requestId}/proposal/accept`, `/proposal/reject`, and `/proposal/request-another-slot`. Only rejection takes a JSON body, `{ "reason": "..." }`. Responses contain the request lifecycle and applicable confirmation or recorded response fields. A matching trimmed rejection replays the original result. A different reason returns a conflict without changing the stored reason. Another-slot intent records the first timestamp and preserves the proposal. It makes the original offer non-actionable and starts no replacement, workforce process, or inference call.

All responses take the existing request lock. Acceptance also uses Task 3.1 resource locks and complete interval revalidation of the trusted persisted proposal. It commits the accepted request, one confirmed appointment, and one `Sent` in-app acknowledgement together. Appointment occupancy represents the reservation. Replayed acceptance returns the same appointment. An ambiguous commit is checked in a fresh scope under the same request lock, without automatically repeating the write. No email or SMS is delivered.

The existing owner-only status response provides the proposed resource labels, facility-local time zone, expiry, and allowed actions. It returns confirmed appointment details only for a matching persisted confirmation. The request details page uses those values, disables concurrent actions, and refreshes account-scoped status, details, and list queries. In-app acknowledgement is shown on that page. The task adds no notification inbox.

**Frontend verification.** The production build and targeted lint of all six changed frontend files passed. Repository-wide lint reported two errors in the unchanged `AuthContext.tsx`, at the context export and at the synchronous state update in an effect. Backend build emitted existing package warnings and two assertion-style warnings in the Task 3.2 tests. Browser and developer manual verification remain pending.

### Verification commands and manual checks

Run the backend commands from `backend`. For migrations and PostgreSQL tests, use a fresh disposable database, confirm the Task 3.1 baseline, and check for duplicate linked appointment groups before applying Task 3.3. Set `CAP_SCHEDULING_TEST_CONNECTION` to that database. Retained fixtures can change the earliest slot seen by global proposal searches.

```powershell
dotnet restore HospitalManagement.sln
dotnet build HospitalManagement.sln -c Release --no-restore
dotnet ef migrations has-pending-model-changes --project src/HospitalManagement.Infrastructure --startup-project src/HospitalManagement.API --configuration Release --no-build
dotnet ef database update 20261212120000_AddSchedulingFoundation --project src/HospitalManagement.Infrastructure --startup-project src/HospitalManagement.API --configuration Release --no-build
dotnet ef database update 20261213044705_ConfirmAppointmentProposal --project src/HospitalManagement.Infrastructure --startup-project src/HospitalManagement.API --configuration Release --no-build
dotnet test HospitalManagement.sln -c Release --no-build --filter "Category!=PostgreSQL"
dotnet test tests/HospitalManagement.Scheduling.Tests/HospitalManagement.Scheduling.Tests.csproj -c Release --no-build --filter "Category=PostgreSQL"
```

From `frontend`, run the production build and lint.

```powershell
npm.cmd run build
npm.cmd run lint
.\node_modules\.bin\eslint.cmd src/features/appointment-requests/components/AppointmentProposalResponse.tsx src/features/appointment-requests/components/triage/triagePresentation.ts src/features/appointment-requests/pages/AppointmentRequestDetailPage.tsx src/features/appointment-requests/services/appointmentRequestService.ts src/services/api/apiClient.ts src/services/api/apiEndpoints.ts
```

The following developer manual checks remain pending. Use a disposable environment with two Patient accounts, a workforce account, and test proposals.

| Action | Expected result |
| --- | --- |
| Open a pending proposal, review names, local times, and expiry, accept, then reload. | Only the persisted confirmation displays its reference. One linked Confirmed appointment and one Sent InApp acknowledgement exist. The offer's resource allocation matches the appointment. |
| Repeat acceptance and race it against rejection and requesting another slot. Also occupy a required resource after proposal generation. | Matching acceptance retries return the same confirmation. Competing responses serialize. Stale availability returns a slot conflict and commits no partial records. |
| Reject with surrounding whitespace, then replay with the trimmed reason and with a different reason. | Matching replay returns the original rejection. A different reason returns `proposal_rejection_mismatch` and does not modify the stored reason. |
| Ask for another slot on an actionable and an expired offer. Repeat after refreshing. | The original proposal and first timestamp persist. It cannot be accepted or rejected afterward. The page reports that another slot was requested. No replacement, history append, or inference runs. |
| Call the response routes anonymously, as workforce, and as a second Patient. | Unauthorized callers receive the appropriate denial. Other-owned requests return `404`. No clinical, lock, or storage details are disclosed. |
| Double-click a response, let the offer expire on screen, and interrupt a confirmation around commit. | The UI prevents duplicate submissions, disables elapsed accept and reject actions, and refreshes status before offering a retry. Durable confirmation remains singular. |

## Patient appointment cancellation

Patients can cancel their own confirmed appointment through the instant exactly 24 hours before the scheduled start. The server checks the current UTC time after acquiring the scheduling locks and records `Cancelled by patient` and the cancellation timestamp. The accepted request remains as proposal history.

The cancellation lock operation shares the existing facility and deterministically ordered patient and resource locks. The reservation lock operation still activates the guarded insertion path for new appointments. Cancellation reloads the owned appointment for update and releases tracked Booked rows that match the appointment, facility, actual assigned resources, and protected interval, including the rounded final slot. Cancellation and release commit together. The existing conflict query excludes cancelled appointments. The existing database columns support the feature.

The patient detail page confirms the action, uses the linked appointment ID internally, and refreshes status after cancellation. Status returns the actual appointment state, cutoff, and eligibility. The detail page retains slot details and removes the action when the appointment is cancelled. Patient appointment screens omit raw reference IDs.

### API examples

Use the authenticated Patient JWT and the actual appointment ID obtained from the owner status response.

```http
POST /api/appointments/11111111-1111-1111-1111-111111111111/cancel
Authorization: Bearer <patient-token>
```

Eligible cancellation returns HTTP 200.

```json
{
  "status": "Cancelled",
  "cancelledAt": "2027-01-11T08:30:00+00:00"
}
```

Inside the 24-hour window the same request returns HTTP 409 with ProblemDetails containing these fields.

```json
{
  "status": 409,
  "code": "appointment_cancellation_window_closed",
  "detail": "The 24-hour cancellation window has closed."
}
```

Unknown and unowned appointments both return HTTP 404. Repeating cancellation returns HTTP 409 with `appointment_already_cancelled`. Other non-confirmed appointments return `appointment_not_confirmed`.

### Developer checks

1. Confirm an appointment more than 24 hours away for each visit type. Open it as its owner, select **Keep appointment** first, then confirm cancellation. Check that the status changes immediately, the slot details stay visible, and the cancellation action disappears.
2. Check `Appointments` for the cancelled status, timestamp, and reason. Compare the original availability IDs and intervals with the released rows. Each should be Available with a null booking reference. Verify both protected rows per resource for a 45-minute Consultation and check the patient history for retained request details.
3. With the controlled test clock, cancel exactly at the cutoff and verify success. Try one tick after and after appointment start and verify conflict without changes. In the browser, check the disabled action and explanation on a confirmed appointment inside the window.
4. Check that pending proposals and terminal appointments offer no cancellation action. Send repeat and cross-patient requests directly and verify 409 and 404 respectively. Check 401 without a token and 403 for an authenticated non-patient.
5. Book the released slots for another appointment. Check the PostgreSQL regression cases for rollback before commit, concurrent cancellation, and acceptance competing with cancellation. Run the existing scheduling guard and proposal response tests.

Build, automated tests, database checks, and browser verification are pending developer execution.

## Testing and remaining work

- **Coverage.** The solution contains xUnit Domain, triage, and scheduling test projects. The scheduling project has TZDB tests and opt-in PostgreSQL coverage. The frontend provides `dev`, `build`, `lint`, and `preview` scripts, with no test script.
- **Account management.** An existing Administrator can register users and view account details. Staff Members can register and list patients. A first-administrator bootstrap path remains pending.
- **Core portal workflow.** The developer confirmed appointment intake through `AwaitingTriage`. Task 2.2 adds triage orchestration, Task 3.1 adds the scheduling foundation, Task 3.2 adds automatic proposals, and Task 3.3 adds patient responses and appointment confirmation. Appointment management, rescheduling, and cancellation remain future work.
- **Other portal workflows.** Clinical records and lab report access, insurance verification, billing and payments, documents, messaging, medication refills, reminders and notifications, and portal settings have modeled foundations where described above. Their user-facing workflows are pending, along with localization.
- **Operational readiness.** Persistent automated role and session tests, browser-level cookie and logout verification in the deployment environment, and applying migrations as part of deployment remain open. The API startup does not apply migrations automatically.

