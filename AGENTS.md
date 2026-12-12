# Patient Portal — Codex Project Instructions

This repository contains a Hospital Management / Patient Portal application. The backend uses .NET 10, ASP.NET Core, EF Core, and PostgreSQL. The frontend uses React, TypeScript, Vite, and SCSS. The approved design includes a separate Python FastAPI service for traditional ML inference.

## Documentation authority

Use this order for design decisions and implementation status.

1. Latest explicitly approved architectural decisions.
2. [Architecture Decisions](docs/architecture/Architecture_Decisions.md).
3. [Current DDD Domain Model](docs/architecture/DDD_DomainModel.md).
4. [Architecture](docs/architecture/Architecture.md).
5. [Original project requirements](docs/requirements/PatientPortalRequirement.md).
6. [Project So Far](docs/implementation/Project_So_Far.md) for implementation status.

Before making changes, read the relevant documents, [Domain Layer Architecture Guidelines](docs/architecture/Domain_Layer_Architecture_Guidelines.md), and the scoped instructions for [backend](backend/AGENTS.md) or [frontend](frontend/AGENTS.md). The [Five-Day Implementation Plan](docs/implementation/Five_Day_Implementation_Plan.md) tracks approved tasks, and the [Codex task template](docs/implementation/CODEX_TASK_TEMPLATE.md) provides the task brief format. If documents or source code still conflict, name both sources and explain the impact. Obtain approval before changing an unresolved material decision.

## Architecture and security

- Keep one bounded context and the four existing Clean Architecture layers. API controllers call Application Service interfaces. Application Services orchestrate use cases and define repository and technical contracts. Infrastructure implements those contracts. Keep the Domain independent of persistence, HTTP, and framework details.
- Do not introduce MediatR, CQRS, use-case handlers, or generic entity, aggregate root, or value object base classes. `Domain/Common` is reserved for global exceptions.
- Treat `UserAccount` as an Aggregate Root. Preserve aggregate boundaries and existing behaviors. Inspect and reuse what exists before adding a type or changing an invariant.
- Support authentication for Patient, Doctor, Nurse, StaffMember, and Administrator. Preserve JWT, refresh rotation and revocation, secure cookie handling, and role authorization. Enforce patient eligibility and data ownership in the appropriate use cases. Keep secrets in external configuration.
- FastAPI receives de-identified inputs and returns only an urgency score from 0 to 100 and inference metadata from a traditional ML model. .NET owns emergency rules, urgency bands, workflow decisions, explanations, and persistence. Inference failure keeps the request pending and cannot default to Routine or automatically confirm an appointment. Use the decision record for the complete contract.

## Execution and reporting

1. Inspect the existing implementation, requirements, decisions, and progress. Identify reusable code, affected layers, and any open decision.
2. Scope the change to the current task. For full-stack work, review the backend contract before integrating the frontend. Preserve established directories and conventions.
3. Use EF Core migrations only for required schema changes. Preserve existing data and migration history. Keep changes incremental and avoid unrelated refactoring or dependencies.
4. Review the changed source and provide a manual verification checklist. Follow the verification restrictions below.
5. Report changes, reuse, endpoint and schema impact, verification, and remaining issues. Update the canonical progress document with verified results. Task scope comes from the current request.

## Coding style

- Prefer simple, explicit methods and direct calls. Avoid unnecessary explicit delegate-based indirection (`Func<>`, `Action<>`, or custom delegates) when ordinary methods are clearer. Keep useful architectural abstractions such as Application Service interfaces and repository interfaces.

## Verification and Testing Responsibility

The developer (human) is responsible for performing and confirming application runtime testing.

### Codex responsibilities

Codex must:

- Inspect the implementation and reason about potential defects.
- Implement the requested functionality.
- Review its own code changes.
- Identify relevant manual testing scenarios.
- Provide clear, step-by-step manual verification instructions.
- Report what was implemented and what remains unverified.

### Testing restrictions

Codex may inspect and review source. Unless explicitly authorized by the developer, Codex must not:

- Run restore, build, test, lint, or other automated verification commands.
- Launch the application for manual testing.
- Perform browser-based testing.
- Execute API integration tests.
- Run database or EF Core migration commands, including database verification scripts.

Codex must not interpret successful compilation as proof that the feature works correctly.
Report build, test, runtime, and manual verification results only when there is evidence for that specific check.

### Manual verification checklist

For every implementation task, Codex must provide a checklist containing:

1. Preconditions and setup.
2. Steps the developer should perform.
3. Expected results.
4. Negative and authorization scenarios.
5. Persistence and data-integrity checks where applicable.
6. Known limitations.

The developer will execute these checks and communicate the results.

Do not mark manual verification as passed until the developer explicitly confirms it.
