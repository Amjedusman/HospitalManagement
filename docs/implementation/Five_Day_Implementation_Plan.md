# Five-Day Implementation Plan

This document records the approved task sequence available at reconciliation. The [original three-week project plan](../requirements/PatientPortalRequirement.md#9-three-week-plan) remains the source for the capstone milestones. This implementation tracker does not assign those milestones to days without approval.

| Day | Task | Status |
| --- | --- | --- |
| Day 1 | Task 1.1 — Backend Foundation and Integration Audit | Completed. Browser-level cookie and logout verification remains pending. See the [historical results](Project_So_Far.md#day-1-task-11--backend-foundation-and-integration-audit). |
| Day 1 | Documentation reconciliation | Complete. Canonical documents and instructions reconciled. |
| Day 1 | Task 1.2 — Patient Profile Management | Completed. See the [historical results](Project_So_Far.md#day-1-task-12--patient-profile-management). |
| Day 1 | Task 1.3 — Patient Appointment Request Workflow | Completed. The developer confirmed the workflow through `AwaitingTriage`. See [Task 1.3](Project_So_Far.md#day-1-task-13--patient-appointment-request-workflow). |
| Day 1 | Task 1.4 — Structured Clinical Inputs and Catalogue | Implemented. The developer confirmed autocomplete works. Broader regression and target migration checks remain unconfirmed. See [Task 1.4](Project_So_Far.md#day-1-task-14--structured-appointment-request-inputs). |
| Day 2 | Task 2.1 — Standalone Python ML Inference API | Implemented. The developer reported successful standalone API interactions, including a prediction. See [Task 2.1](Project_So_Far.md#day-2-task-21--standalone-python-ml-inference-api). |
| Day 2 | Task 2.2 — .NET and FastAPI Integration | Implemented with live triage disabled by default. PostgreSQL and live service verification remain pending. See [Task 2.2](Project_So_Far.md#day-2-task-22--net-and-fastapi-integration). |
| Day 2 | Task 2.2A — Backend Triage Policy and Patient API Reconciliation | Implemented and source-reviewed. Build, automated tests, and developer verification remain pending. See [Task 2.2A](Project_So_Far.md#day-2-task-22a--backend-triage-policy-and-patient-api-reconciliation). |
| Day 2 | Task 2.2B — Four-Band Triage Policy and Patient Status Contract | Implemented and source-reviewed. Build, automated tests, and developer verification remain pending. See [Task 2.2B](Project_So_Far.md#day-2-task-22b--four-band-triage-policy-and-patient-status-contract). |
| Day 2 | Task 2.3 — Patient Triage Experience | Patient status, history labels, and the read-only confirmation check implemented. Score-based emergency guidance awaits clinical approval. See [Task 2.3](Project_So_Far.md#day-2-task-23--patient-triage-experience). |
| Day 3 | Task 3.1 — Scheduling and Resource Availability Foundation | Build and migration verified. All 96 automated tests passed. Operator import and replay verified on disposable PostgreSQL. The full developer manual checklist remains pending. See [Task 3.1](Project_So_Far.md#day-3-task-31--scheduling-and-resource-availability-foundation). |
| Day 3 | Task 3.2 — Appointment Resource Proposal Generation | Release build and EF model check passed. All 109 automated tests passed, including 16 on disposable PostgreSQL. The developer manual checklist remains pending. See [Task 3.2](Project_So_Far.md#day-3-task-32--appointment-resource-proposal-generation). |
| Day 3 | Task 3.3 — Patient Proposal Response and Appointment Confirmation | Implemented and source-reviewed. Release build, EF model check, 129 backend tests, frontend build, and changed-file lint passed. Full frontend lint is blocked by two existing authentication-context errors. Developer manual verification remains pending. See [Task 3.3](Project_So_Far.md#day-3-task-33--patient-proposal-response-and-appointment-confirmation). |
| Day 3 | Task 3.1 revision — Rolling Availability and Urgency Arbitration | Implemented in source. Build, tests, migrations, and developer verification pending. See the Task 3.1 revision in Project So Far. |
| Day 4 | Scope awaiting approval | Unscheduled |
| Day 5 | Scope awaiting approval | Unscheduled |

Use the [Codex task template](CODEX_TASK_TEMPLATE.md) for approved task briefs. Record implementation and verification evidence in [Project So Far](Project_So_Far.md).
