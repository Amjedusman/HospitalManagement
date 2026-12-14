# Architecture Decisions

This record captures explicit architectural approvals from the documentation reconciliation and project instructions. The [requirements](../requirements/PatientPortalRequirement.md) preserve the original business brief. The [progress record](../implementation/Project_So_Far.md) records implementation evidence.

## Authority order

1. Latest explicitly approved architectural decisions.
2. This Architecture Decisions record.
3. [Current DDD Domain Model](DDD_DomainModel.md).
4. [Architecture](Architecture.md).
5. [Original project requirements](../requirements/PatientPortalRequirement.md).
6. [Project So Far](../implementation/Project_So_Far.md) for implementation status.

Use [Domain Layer Architecture Guidelines](Domain_Layer_Architecture_Guidelines.md) as implementation guidance under this order. Identify remaining conflicts explicitly and seek approval before making an unapproved material decision. A code comment or older draft can explain current implementation history, but it cannot supersede a current approval.

## Approved decisions

| Area | Decision |
| --- | --- |
| Bounded context | One Patient Portal bounded context. Capability folders organize the domain within it. |
| Backend architecture | Four-layer Clean Architecture using Domain, Application, Infrastructure, and API. Controllers invoke Application Service interfaces. Application Services orchestrate use cases. MediatR, CQRS, and use-case handlers are excluded. |
| Persistence boundary | Repository interfaces belong in Application. Infrastructure owns their implementations, EF Core mappings, and PostgreSQL persistence. |
| Account ownership | `UserAccount` is an Aggregate Root. Patient, Doctor, Nurse, StaffMember, and Administrator retain separate profile identities and reference the account by `UserAccountId`. |
| Authentication | All five roles authenticate. Preserve JWT access tokens, refresh-token rotation and family revocation, secure cookie transport, and role authorization. Established-patient eligibility and patient-data ownership remain separate requirements. |
| Inference service | A separate Python FastAPI service runs a traditional ML model. The approved score range is 0–100. A successful prediction returns the score, model ID, model version, inference status, and inference latency. The standalone API echoes `request_id` for correlation. |
| Inference request construction | .NET sends the nine contract features from persisted input. Catalogue selections use their canonical names directly. Development synthetic fixtures can also send a persisted Other entry as one array value. Non-fixture Other input remains pending for review. There is no operator-maintained catalogue or enum mapping. A fresh inference correlation UUID is echoed by FastAPI. The appointment request ID stays in .NET. |
| Fitted vocabulary | The existing artifact encodes exact fitted values. Unseen text can reach FastAPI but contributes no recognized category. Empty lists retain the fitted missing representation. The Python adapter preserves list boundaries when an input contains the training delimiter. The model and score policy are unchanged. |
| Triage authority | .NET owns emergency rules, urgency bands, workflow decisions and transitions, explanations and contributing factors, persistence, and history. Emergency rules operate independently of inference. Python produces no diagnosis, treatment advice, workflow decision, band, or resource recommendation. |
| Inference failure | Keep the request pending, record the failure, and allow an explicit retry where eligible. An unchanged clinical blocker prevents further inference. No failure assigns a Routine decision or confirms an appointment. |
| Task 2.2B score policy | Policy `appointment-triage` version `2.0` classifies the received score before any additional rounding. `[0,30)` is Routine, `[30,61)` is Soon, `[61,80)` is Urgent, and `[80,100]` is Emergency. Routine and Soon use their corresponding workflow decisions. Urgent and Emergency both use `ReferToClinicalStaff`. Historical versions and their recorded outcomes remain intact. |
| Patient triage status | The owner-only status response separates the request lifecycle, patient stage, urgency band, and workflow outcome. A verified deterministic emergency may return its persisted approved guidance. Development fixture wording stays private. Both Emergency paths display the same immediate assistance alert and India emergency number 112. Score-based Emergency has no additional model-derived guidance. Scores, internal block reasons, and audit details stay private. |
| Verified appointment confirmation | The owner-only status read may return `AppointmentConfirmed` for an accepted request when an existing appointment matches both the request and patient IDs, has `Confirmed` status, and has a confirmation timestamp. Reading status creates no appointment or booking. |
| Ordinary proposal eligibility | A verified saved Routine, Soon, or Urgent assessment can enter scheduling. Urgent retains the saved referral decision while scheduling is pending and completes clinical referral when no safe slot can be offered. Emergency goes directly to referral without ordinary scheduling and shows India emergency number 112. |
| Scheduling availability | Exact common 30-minute Available rows define bookable time. Routine uses the visit duration and protects every consecutive row needed to cover it. Soon and Urgent use one row. Missing or unsupported mandatory resources make the candidate ineligible. Assignments remain separate from availability. |
| Rolling facility availability | Administrators seed the configured number of UTC calendar dates starting today for assigned clinicians and active rooms. The additive weekday schedule is 08:30–12:00 and 13:00–17:30 UTC in half-hour rows. Existing rows are preserved. Facility time zone remains display metadata. |
| Facility and department selection | Administrator Doctor and Nurse registration adds the selected facility assignments in the account and profile transaction. Availability remains separately provisioned. New patient submissions require a facility and department. Doctor registration and appointment requests use one fixed frontend department list, and the backend matches persisted Doctor values without regard to casing or outer spaces. New proposals and confirmation enforce the stored facility and department. Facility visit-type compatibility no longer gates booking, including for legacy requests. Existing provisioning metadata is retained. Urgency-specific duration, visit resource rules, availability, and conflicts still apply. |
| Appointment reservation and priority | Urgent outranks Soon, and Soon outranks Routine for persisted actionable, overlapping offers at the same facility sharing a required resource. Same-band first successful acceptance wins. Publication and response share scheduling locks. Acceptance books every protected availability row, confirms the appointment, and saves the acknowledgement in one transaction. Confirmed appointments are preserved. |
| Task 3.2 proposal generation | The existing dispatch attempts one ordinary proposal after a matching Routine or Soon triage result has committed. A final triage retry reuses the recorded result and can retry generation in a separate scope and transaction. Existing active proposals are reused. Expired and terminal proposals are preserved. Proposals do not hold resources. |
| Proposal search and expiry | Visit requirements and proposal expiry use operator configuration. Routine uses the configured duration and preferred date range. Soon starts at the preferred earliest date through the booking limit. Both try the preferred UTC period before falling back on the same date. Urgent searches the full booking window chronologically. All search and confirmation paths revalidate eligibility and conflicts. Expiry cannot exceed the proposed start. |
| Task 3.3 proposal response | Owner-only patient actions serialize under the appointment-request lock. Acceptance revalidates and stages the exact proposed appointment, then commits its confirmation, the accepted request, and one in-app acknowledgement together. Repeating an accepted response returns the existing appointment. A rejected proposal retains its original reason. An identical trimmed reason replays the result, while a different reason conflicts. |
| Another-slot intent | An unbooked request with a pending or expired proposal may record the first another-slot timestamp. The original proposal is preserved and can no longer be answered. This records intent only and does not invoke triage or generate a replacement. |
| Initial triage and retry | The API dispatches one initial attempt after submission commits. The same use case supports explicit owner-only retry. PostgreSQL persists each current attempt and resulting transition together. Clinical configuration and model compatibility evidence are required for live execution, which defaults to disabled. |

## Reconciled conflicts and implementation gaps

| Earlier wording or current code | Reconciliation |
| --- | --- |
| Older architecture and DDD drafts treated `UserAccount` as a non-root entity with unresolved ownership. The current source comment still says this. | The approved model treats it as a root. The comment is a documented source discrepancy. The reconciliation does not alter account behavior or persistence. |
| The older DDD draft and the comment on `TriageDecision` describe a three-class classifier response. | The three values remain the current .NET workflow enum. The approved Python response is a score plus metadata. The source comment predates this boundary. |
| The original brief assigns bands, decisions, explanations, and resource needs to the “AI triage assistant.” | Read that as the behavior of the portal's triage workflow. .NET owns those outputs, and Python supplies inference only. Original business expectations, including the decision history and patient-facing outcome, are preserved. |
| The original brief limits portal access to established patients. The implemented authentication API supports workforce roles alongside Patient. | The five roles authenticate for their respective areas. Patient eligibility and data ownership still apply, and the exact eligibility rule is open. |
| Older guidance excludes a generic Domain `Common` area and reads like a full-domain implementation task. | `Domain/Common` is reserved for global domain exceptions. Task scope comes from the current request. |
| The older DDD draft describes profile registration as future work and excludes Administrator from patient registration. | The verified API currently permits patient registration by Administrator and StaffMember. This is an implementation fact. Administrative registration and established-patient access or self-registration are separate workflows. |
| The standalone FastAPI response previously rounded the score and enforced only the lower bound in its schema. | FastAPI returns the model score without decimal rounding and rejects non-finite scores and scores outside 0–100. .NET still validates the response and owns the classification policy. |

## Decisions still open

- Production emergency catalogue rules and wording, clinical handling of free-text-only symptoms, and any separate escalation action still require approval. The approved general emergency alert directs patients to immediate assistance and 112 for both sources.
- Clinical staff's own review workflow remains excluded by the original brief. The portal records referral or pending review for follow-up.
- Task 2.1 uses a `RandomForestRegressor` trained on synthetic educational data. Future model selection and clinical evaluation criteria remain open.
- Established-patient eligibility and credential provisioning remain open in the [original requirements](../requirements/PatientPortalRequirement.md). The authorization policy for future patient onboarding needs approval if it differs from the current registration endpoints.
