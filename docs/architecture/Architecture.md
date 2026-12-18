# Patient Portal Architecture

The Patient Portal is a single bounded context. The .NET backend is a modular monolith organized by hospital capabilities. React provides the web interface. A standalone FastAPI process provides traditional ML inference.

[Approved decisions](Architecture_Decisions.md) govern the design. See the [domain model](DDD_DomainModel.md) for ownership and behavior and [project progress](../implementation/Project_So_Far.md) for implemented and verified scope.

## Backend responsibilities and dependencies

| Project | Project references | Responsibility |
| --- | --- | --- |
| Domain | None | Business vocabulary, aggregate roots, entities, value objects, enums, policies, and domain exceptions. |
| Application | Domain | Application Service interfaces and implementations, feature DTOs, repository interfaces, and abstractions for unit of work and security. |
| Infrastructure | Application and Domain | EF Core and PostgreSQL, repository implementations, persistence mappings and migrations, and technical adapters. |
| API | Application and Infrastructure | ASP.NET Core controllers, HTTP binding, authentication and authorization, CORS, ProblemDetails, and dependency injection. |

Controllers call Application Service interfaces for use cases. Application Services invoke domain behavior and use Application contracts for persistence or technical services. Infrastructure implements the contracts. API wires the implementations at startup. The project uses Application Services throughout and excludes MediatR, CQRS, and use-case handlers. ASP.NET Core's `IExceptionHandler` is HTTP middleware infrastructure.

## Repository structure

```text
backend/
  HospitalManagement.sln
  src/
    HospitalManagement.Domain/
    HospitalManagement.Application/
      Features/
        Patients/
          DTO/Requests/
          DTO/Responses/
          interfaces/
          Service/
      Abstractions/
        Persistence/Repositories/
        Persistence/UnitOfWork/
        Security/
    HospitalManagement.Infrastructure/
      Persistence/Configurations/
      Persistence/Context/HospitalManagementDbContext.cs
      Persistence/Migrations/
      Repositories/
    HospitalManagement.API/
      Controllers/
      Errors/
  tests/HospitalManagement.Domain.Tests/
frontend/
  src/app/
  src/features/
  src/services/api/
  src/styles/
patient-triage-fastapi/
  app/
  artifacts/
  tests/
```

Use the existing feature directories and types when extending a use case. The Patients feature uses `interfaces/`. Other Application features use `Interfaces/`. Infrastructure's `Repositories/` directory is a sibling of `Persistence/`. FastAPI's local `artifacts/` directory is Git-ignored.

## Authentication and frontend

`UserAccount` is the approved Aggregate Root for login identity. Patient, Doctor, Nurse, StaffMember, and Administrator profiles reference the account by ID. All five roles authenticate. Role and patient-data ownership checks belong at the appropriate API and application boundaries.

The API issues JWT access tokens. The frontend keeps the access token in memory and sends it as a bearer token. The API uses a secure HTTP-only cookie for the rotating refresh token. PostgreSQL stores token hashes and family state. Refresh and logout coordinate writes to the same family, and JWT validation checks that its session family is active.

The React and TypeScript frontend uses Vite, React Router, SCSS, a shared Axios client, and TanStack Query where established. Preserve the existing authentication context and role-protected routes. Keep credentials in external configuration. Development CORS allows the configured frontend origin and credentials.

## Scheduling and availability

Availability rows define bookable UTC periods. Administrator seeding, proposal publication, and confirmation coordinate with existing PostgreSQL resource locks. Offers do not book rows. Lab uses an active Laboratory room. Immunization uses an assigned nurse and active Treatment room. Doctorless bookings retain patient, room, and applicable nurse conflict checks and locks. Acceptance validates the saved urgency, arbitrates overlapping actionable offers, and commits the protected rows with the appointment. Patient cancellation takes the same facility and resource locks, reloads the confirmed appointment, and releases its booked rows within the same transaction. Availability release covers the original protected interval. The insertion guard continues to protect appointment creation, and cancelled appointments are excluded from active conflicts.

## Standalone inference and .NET triage

FastAPI loads the fitted `RandomForestRegressor` pipeline, validates inference inputs, applies the model's preprocessing, and returns an urgency score with inference metadata. The standalone [Task 2.1 progress entry](../implementation/Project_So_Far.md#day-2-task-21--standalone-python-ml-inference-api) records the current API contract and verification evidence.

Appointment submission commits at `AwaitingTriage` before the API starts an initial triage attempt. .NET uses trusted, persisted clinical data for de-identified inference inputs and owns emergency rules, decision mapping, explanations, audit persistence, workflow transitions, and failure handling. Live execution defaults to disabled. See the [approved boundary and open decisions](Architecture_Decisions.md).
