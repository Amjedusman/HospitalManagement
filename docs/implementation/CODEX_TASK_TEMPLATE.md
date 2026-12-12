# Codex Task Template

Copy this outline into a task brief and fill it with the approved scope. Check the [authority order](../architecture/Architecture_Decisions.md#authority-order), [current progress](Project_So_Far.md), and relevant `AGENTS.md` instructions before starting.

## Task and scope

- Day and task identifier
- User outcome and acceptance criteria
- Allowed changes and out-of-scope work
- Approved design decisions and any new approval required
- API, authorization, data ownership, and persistence requirements when relevant

## Inspect first

- List the relevant requirements and current implementation files inspected.
- Identify existing services, repositories, aggregates, and UI that can be reused.
- Record conflicts, missing decisions, and the files and layers expected to change.

## Implement and verify

- Work within the approved task. For a full-stack task, inspect the backend contract before integrating the UI.
- Prepare EF Core migrations only for required schema changes. Follow the root verification restrictions for migration commands.
- Codex inspects and reviews the changed source and supplies manual verification steps with prerequisites, expected results, and failure conditions. The developer runs and confirms the checks. Codex runs verification commands only with explicit authorization.
- Report implemented, source-reviewed, build-verified, tested, and manually verified status separately. Record the evidence for each and mark outstanding checks as pending.

## Completion report

- Implemented functionality and verification status
- Files created and modified
- Existing functionality reused
- API and database changes, including migrations if applicable
- Verification evidence, known issues, and decisions still open
- Implementation status and observed verification results in [Project So Far](Project_So_Far.md)
