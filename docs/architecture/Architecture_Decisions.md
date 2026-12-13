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
| Patient triage status | The owner-only status response separates the request lifecycle, patient stage, urgency band, and workflow outcome. A verified deterministic emergency may return its persisted approved guidance. Development fixture wording stays private. Score-based Emergency has null emergency guidance pending clinical approval. Scores, internal block reasons, and audit details stay private. |
| Verified appointment confirmation | The owner-only status read may return `AppointmentConfirmed` for an accepted request when an existing appointment matches both the request and patient IDs, has `Confirmed` status, and has a confirmation timestamp. Reading status creates no appointment or booking. |
| Ordinary proposal eligibility | An ordinary proposal requires a `Triaged` request and a Routine or Soon decision. Referred requests require a separate clinical review flow. Future priority is Emergency, Urgent, Soon, then Routine. Proposal generation follows the scheduling foundation. |
| Scheduling availability | Concrete candidates must fit the portal booking window, local facility operating hours, and the full available intervals of each required resource. Facilities support concurrent appointments using independent resources. Clinician assignments and facility-scoped availability are separate records. Missing or unsupported mandatory resource availability makes the candidate ineligible. |
| Facility operating policy | Operators supply weekly hours in a named IANA time zone and dated overrides that replace the applicable local day. An empty override closes the date. Scheduling evaluates UTC appointment instants against facility-local time using TZDB. The operator command supplies additive data through the existing backend deployment boundary. |
| Appointment reservation | Guarded validation and staging use the caller's PostgreSQL transaction. Infrastructure locks facility policy and the patient and selected resources before re-reading. The existing Unit of Work saves and commits the appointment within that transaction. A failed scheduling write requires a fresh scope. Future appointment writers use this protocol. |
| Task 3.2 proposal generation | The existing dispatch attempts one ordinary proposal after a matching Routine or Soon triage result has committed. A final triage retry reuses the recorded result and can retry generation in a separate scope and transaction. Existing active proposals are reused. Expired and terminal proposals are preserved. Proposals do not hold resources. |
| Proposal search and expiry | Operator-managed .NET configuration supplies visit duration, resource requirements, and proposal lifetime with no defaults. Candidate starts come from actual scheduling boundaries within the portal booking window. Routine searches the preferred UTC dates and ranks preferred doctor and facility matches before start time. An absent latest date extends the search through the booking limit. Soon ranks earliest start first and uses the same resource preferences for ties. Time-of-day ranking is deferred. Expiry cannot exceed the proposed start. |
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

- Production emergency catalogue rules and wording, clinical handling of free-text-only symptoms, and any separate escalation action still require approval. Task 2.3 must cover the patient Emergency experience for both sources, including an approved instruction to contact emergency services immediately. If the API cannot supply approved score-based guidance, add the minimal API or configuration support within Task 2.3.
- Clinical staff's own review workflow remains excluded by the original brief. The portal records referral or pending review for follow-up.
- Task 2.1 uses a `RandomForestRegressor` trained on synthetic educational data. Future model selection and clinical evaluation criteria remain open.
- Established-patient eligibility and credential provisioning remain open in the [original requirements](../requirements/PatientPortalRequirement.md). The authorization policy for future patient onboarding needs approval if it differs from the current registration endpoints.
