# Capstone Project: AI-Assisted Patient Portal for Appointments and Care Administration

> Reading note. This document preserves the original project requirements. The [approved architecture decisions](../architecture/Architecture_Decisions.md) define the division of responsibilities between .NET and the AI inference service. [Project So Far](../implementation/Project_So_Far.md) records delivery status.

| Item | Details |
|---|---|
| Duration | 3 weeks |
| Technology | Your choice (Angular or React front end; Java or .NET back end) |
| Approach | Apply the healthcare domain knowledge and Domain-Driven Design principles taught in the training |

## 1. Original Brief

> A web portal for patients of a clinic, with an AI covering the intelligent handling of appointment requests.
> Only established patients can access the portal. Through it a patient can:
> - Schedule and manage appointments (book room, doctor, nurse and facility; change; cancel; get an alert as acknowledgement)
> - Edit demographic information
> - Change insurance details (status becomes "Pending"; the doctor's office verifies manually with the insurer and updates the status; the patient gets an alert)
> - Get reminders for lab, immunization and appointments, a configurable "X-Day" before the booked date (set by the administrator)
> - View current and last bills and lab reports (X-Ray, CT scan, MRI and others), and pay outstanding bills
> - Use an Inbox and Outbox for messages, and receive emails on the registered email id
> - Request a medication refill
> - Download and print documents (for example the CCR document)
> - Use the portal in the configured language and format (localization and globalization, set by the administrator)
>
> Rough use case flow:
> - Portal Entry (patient request)
> - Business Layer with some business validations on the domain objects
> - AI layer which will do AI based triage of the appointment request

## 2. Business Context

A clinic wants its established patients to manage their care administration online instead of phoning the office. The patient asks for an appointment and describes the reason for the visit. The request is checked, and an AI triage assistant decides how urgent it is, what kind of visit and which resources are needed, and proposes a suitable appointment. The patient confirms and receives an alert.

The AI triage assistant handles straightforward requests. It never diagnoses and never tells a patient that a symptom is safe to ignore. Anything urgent, unclear or serious (for example chest pain or breathing difficulty) is **referred to clinical staff** (a nurse or doctor), who take the decision outside this system. In a possible emergency, the patient is told at once to call emergency services.

## 3. What You Have To Build

```mermaid
flowchart LR
    A[Patient] --> B[1. Portal Entry<br/>log in, request appointment,<br/>describe reason for visit]
    B --> C{2. Business Validation<br/>is the request valid?}
    C -- No --> D[Show errors<br/>patient corrects and resubmits]
    C -- Yes --> E[3. AI Triage<br/>assess urgency and needs]
    E --> F[Routine<br/>proposed slot]
    E --> G[Soon / priority<br/>earlier slot and note]
    E --> H[Refer to<br/>clinical staff]
    F --> I[4. Resource Proposal<br/>doctor, nurse, room, facility, time]
    G --> I
    I --> J[5. Appointment Confirmed<br/>alert and email, reminder scheduled]
    H --> K[Patient informed:<br/>a member of staff will contact you]
```

```
Patient → [1 Portal Entry] → [2 Business Validation] → [3 AI Triage] → Decision
                                    │ invalid                              │
                                    ▼                     ┌────────────────┼──────────────────┐
                            errors back to patient     Routine       Soon / priority    Refer to clinical staff
                                                          └───────┬───────┘                    │
                                                                  ▼                            ▼
                                                      [4 Resource Proposal]         Patient informed (staff will contact)
                                                                  ▼
                                                      [5 Appointment Confirmed + alert + reminder]
```

The other portal features (insurance, bills, lab reports, messages, refills, documents) are built around this flow and share the same patient, validation and alert foundations. See 6.6 to 6.12.

## 4. Scope

**Core (every team builds):** established-patient access, appointment request with AI triage, resource proposal and confirmation, change and cancel with alerts, demographic edit, insurance change with Pending status and staff verification, appointment reminders with the administrator's X-Day setting, view of bills and lab reports, and a record of every triage decision.

**Extended (each team builds at least two, and states which):** messaging (Inbox and Outbox), medication refill request, online bill payment (simulated provider), download and print of a document (CCR), localization (at least two languages and formats), email delivery.

**Out of scope:** real identity verification, real payment gateway, real insurance company integration (verification is a manual step by office staff), real email or SMS delivery (a simulated outbox is enough), clinical documentation, and the clinical staff's own review workflow (the system only records the referral and its reasons; the human decision is not built).

## 5. Users

| User | What they do |
|---|---|
| Patient (established) | Requests, changes and cancels appointments, edits details, changes insurance, sees alerts, bills and lab reports |
| Office staff | Verify insurance with the insurer and update its status; see referred requests; send reminders and replies |
| Administrator | Sets the reminder lead time (X-Day) and the localization settings |

## 6. Functional Requirements

### 6.1 Portal Entry and Appointment Request

- Only an established patient can log in. Anyone else is refused.
- A patient sees only their own data.
- The patient requests an appointment in steps: reason for visit and symptoms, preferred date and time, resources needed (doctor, nurse, room, facility), and consent to automated triage.
- The patient can save a draft and continue later.
- On submission, the patient receives a request reference and can check its status at any time.
- The patient can view upcoming and past appointments.

**Information collected**

| Group | Details |
|---|---|
| Visit | Visit type (consultation, follow-up, lab, immunization, procedure), reason, symptoms, how long they have lasted |
| Clinical context | Age, pregnancy, chronic conditions, current medication, allergies |
| Preference | Preferred doctor, date, time window, facility |
| Resources | Doctor, nurse, room, facility |
| Consent | Consent to automated triage and confirmation that the information is true |

### 6.2 Business Validation

The business layer checks the request before it reaches the AI triage. Suggested rules (teams may add more, with reasons):

| # | Rule |
|---|---|
| V1 | The person is an established patient with an active portal account |
| V2 | All mandatory information is provided; email and phone are well formed |
| V3 | The requested time is in the future and within the booking window (for example within 90 days) |
| V4 | The requested time is within the facility's working hours and the doctor's availability |
| V5 | Doctor, nurse, room and facility are free for the whole visit, and none is double-booked |
| V6 | The doctor's specialty and the facility are suitable for the visit type |
| V7 | No overlapping appointment for the same patient |
| V8 | A change or cancellation is allowed only for a confirmed, future appointment, and only before the cut-off (for example 24 hours before) |
| V9 | Answers do not contradict each other (for example "no medication" but a medication listed) |
| V10 | Consent is given |
| V11 | The request moves through valid statuses only |

All errors are reported together so the patient can fix them in one go. An invalid request is not sent to triage.

### 6.3 AI Triage

The AI triage assistant reviews each valid request and makes the decision. For each request it provides:

- an **urgency score** (0–100) and **urgency band** (Routine, Soon, Urgent, Emergency)
- a **decision**: Routine, Soon / priority, or Refer to clinical staff
- the **visit type, duration and resources** needed (for example specialty, whether a nurse, room or facility is required)
- the **key factors** behind the decision and a short plain-language **explanation**

Business expectations of the AI triage assistant:

| # | Expectation |
|---|---|
| T1 | The decision is based only on relevant clinical information (reason, symptoms, duration, age, conditions, medication). It must **not** use characteristics such as gender, religion, ethnicity or insurance status to judge urgency |
| T2 | Personal identifiers (name, contact details, address) are not shared with the AI |
| T3 | Every decision is recorded with the information used, the result and the explanation, so it can be reviewed later |
| T4 | If the AI cannot give a usable answer, the request stays pending and the patient is told it is being processed. It is never booked as routine, or dropped, by default |
| T5 | Certain serious symptoms (for example chest pain, difficulty breathing, signs of stroke, severe bleeding) always lead to the emergency message and a referral to clinical staff, regardless of the AI's score |
| T6 | The AI never diagnoses, names a likely condition or gives treatment advice. It only decides urgency, visit type and resources |
| T7 | The patient is told the outcome in plain language. A referral tells the patient, in general terms, that a member of staff will contact them, not the internal score. A possible emergency tells the patient to call emergency services |

**Guide for decisions (teams can adjust the thresholds)**

| Urgency band | Typical outcome |
|---|---|
| Routine (0–30) | Standard slot as requested |
| Soon (31–60) | Earliest suitable slot, with a note for the doctor |
| Urgent (61–80) | Same-day slot if available, or refer to clinical staff |
| Emergency (81–100) | Emergency message and referral to clinical staff |

### 6.4 Resource Proposal and Confirmation

- The system proposes a slot with the doctor, nurse, room and facility that the AI's visit type and duration call for, respecting the validation rules.
- The patient accepts or rejects the proposal, or asks for another slot.
- On acceptance, the appointment is confirmed with a unique appointment number, and the resources are reserved.
- The patient receives an alert (and an email, if built) as acknowledgement.

### 6.5 Change and Cancel

- The patient can change the schedule or cancel a confirmed appointment (rule V8). A change is re-validated, and re-triaged if the reason or symptoms changed.
- The patient receives an alert for each change or cancellation, and the reserved resources are released.

### 6.6 Demographic Information

- The patient can edit their demographic information (name, address, phone, email, emergency contact). Changes are validated and recorded in the history.

### 6.7 Insurance Details

- The patient can change their insurance details (insurer, policy number, member id, validity).
- Once changed, the status is **Pending**.
- Office staff verify the details with the insurance company (manual). They then update the status in the application.
- The patient receives an alert when the status changes.

### 6.8 Reminders and Alerts

- The patient receives reminders from the doctor's office for appointments, lab tests and immunizations.
- An appointment reminder is sent **X days before** the booked date. X is set by the administrator.
- Alerts are shown in the portal for appointment changes, insurance status, new messages, refills and payments. Where email is built, the same alerts go to the registered email id.

### 6.9 Bills, Payment and Lab Reports

- The patient can view their current and last bills.
- The patient can view lab reports, including X-Ray, CT scan and MRI reports.
- *(Extended)* The patient can pay an outstanding bill through the billing facility (simulated provider).

### 6.10 Messages and Medication Refill (Extended)

- Inbox and Outbox: the patient sends and receives messages with the doctor's office.
- Refill request: the patient requests a refill of a current medication and can see the status. Staff approve or reject.

### 6.11 Documents (Extended)

- The patient can download and print a copy of a document, for example the CCR document.

### 6.12 Localization and Globalization (Extended)

- The portal can be shown in the language and the date, time, number and currency formats chosen by the administrator's settings. Text is not hard coded.

### 6.13 Decision History

- For every appointment request, the system keeps a history: what was submitted, validation result, AI decision and explanation, proposal, patient response, and confirmation or referral, each with date and time.

## 7. Status Lifecycles

**Appointment request:**
`Draft → Submitted → Validated → Under Triage → Routine / Soon / Referred to Clinical Staff → Proposal Accepted → Appointment Confirmed`

`Referred to Clinical Staff` is a hand-off status: the AI's part ends there. Other statuses: Invalid (failed validation), Pending (AI could not respond), Proposal Rejected, Cancelled, Rescheduled, Completed, No-show.

**Insurance details:** `Pending → Verified / Rejected`. A new change by the patient returns the record to Pending.

## 8. Domain and Design Expectations

Teams should apply what they were taught:

- **Healthcare domain:** use correct concepts and terms (established patient, encounter, appointment, triage, urgency, referral, resource, insurance eligibility, bill, lab and imaging report, medication refill, CCR). Explain in one line why each rule exists in business terms.
- **Privacy and safety:** health information is sensitive. Show how access is restricted, how identifiers are kept away from the AI, and how access and changes are logged.
- **Domain-Driven Design:** agree a common business vocabulary and use it everywhere; separate the areas of the business (for example Patient Access, Scheduling, Triage, Insurance Verification, Billing, Communication) and show how they relate; identify the main business objects and the rules each one protects; represent business concepts such as time slot, resource and urgency as proper domain concepts; identify the key business events (for example appointment requested, triage completed, appointment confirmed, insurance changed, insurance verified).

## 9. Three-Week Plan

| Week | Focus | Checkpoint |
|---|---|---|
| 1 | Understand the domain, agree vocabulary, design the business areas and objects. Build portal access, appointment request and business validation, and resource availability | End of week: a request can be submitted and validated |
| 2 | Build AI triage, decision outcomes, patient status view, decision history, proposal and confirmation, change and cancel, alerts | End of week: a request flows from entry to a confirmed appointment or a referral |
| 3 | Insurance, reminders with X-Day, bills and lab reports, chosen extended features. Testing, fixes, documentation, demo preparation | Final demo |

## 10. Deliverables

1. A short design document: business vocabulary, business areas and how they relate, main business objects, rules with reasons.
2. The working application.
3. Test evidence that the validation rules and triage outcomes work.
4. A short user guide on how to run and use the application.
5. A 15-minute demonstration.
6. A one-page reflection from each intern.

## 11. Assessment

| Criterion | Weight |
|---|---|
| Working end-to-end flow | 25% |
| Correct business rules and validations | 20% |
| Quality of AI triage (sensible decisions, explanations, fairness, safety, handling of failure) | 15% |
| Use of healthcare domain and DDD principles | 20% |
| Demonstration and documentation | 10% |
| Individual contribution and ability to explain own work | 10% |

## 12. Demonstration Scenarios

1. An established patient with a routine follow-up requests an appointment: triaged as Routine, a slot with doctor, nurse, room and facility is proposed, accepted and confirmed, with an alert.
2. A request breaking several rules (past date, double-booked room, outside working hours): all errors shown together; the AI triage is not involved.
3. A patient with persistent but non-severe symptoms: triaged as Soon, given an earlier slot, with the explanation shown.
4. A patient describing chest pain: the emergency message is shown and the request is referred to clinical staff by rule, regardless of the AI score.
5. A patient reschedules and then cancels: alerts are sent and the resources are released.
6. A patient changes insurance: status is Pending; office staff verify it and set it to Verified; the patient gets an alert.
7. The administrator sets X-Day to 2: a reminder is produced two days before the appointment.
8. The AI is unavailable: the request stays pending and is not booked by default.
9. A person who is not an established patient tries to log in and is refused.
10. The decision history of one request is shown, including the AI explanation.

## 13. Open Questions

- **Established patient:** how is this defined, and how does a patient get portal credentials?
- **Resources:** must the patient choose all four (room, doctor, nurse, facility), or does the AI and the visit type decide?
- **Extended features:** confirm the "at least two" rule and the default feature set.
- **Alerts:** in-portal only, or also email, SMS or push?
- **Reminders:** do lab and immunization reminders use the same X-Day or their own lead times?
- **Insurance:** are there more statuses than Pending, Verified and Rejected? Can the patient keep using the old insurance meanwhile?
- **Lab reports:** release rules (for example only after the doctor has reviewed them).
- **CCR:** confirm the format (CCR or CCD) and which other documents can be downloaded and printed.
- **Emergency wording:** the exact message and the emergency-symptom list (T5) should be approved by a clinical person.
