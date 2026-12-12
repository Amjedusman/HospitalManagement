# Backend-Specific Instructions

Follow the [root instructions](../AGENTS.md) and its documentation authority order. Consult the [decisions](../docs/architecture/Architecture_Decisions.md), [DDD model](../docs/architecture/DDD_DomainModel.md), [Domain guidelines](../docs/architecture/Domain_Layer_Architecture_Guidelines.md), and [progress](../docs/implementation/Project_So_Far.md) for work in this scope.

- Preserve the four projects in [HospitalManagement.sln](HospitalManagement.sln). Use .NET 10, EF Core, and PostgreSQL.
- Keep DTOs and Application Services under the existing features. Controllers call service interfaces. Application owns repository interfaces, and Infrastructure owns implementations, mappings, and migrations. Keep the existing dependency-injection conventions.
- Preserve aggregate boundaries, including the approved `UserAccount` root. Reuse aggregate behavior. Reserve Domain `Common` for global exceptions. Avoid MediatR, CQRS, use-case handlers, and generic domain bases.
- Preserve JWT and cookie-based refresh rotation and revocation for all five roles. Use the existing centralized ProblemDetails handling and authorization checks.
- Use the approved .NET/FastAPI boundary for any explicitly scoped triage work. A configured placeholder alone does not establish an integration.
- Prefer simple, explicit methods and direct calls. Avoid unnecessary explicit delegate-based indirection (`Func<>`, `Action<>`, or custom delegates) when ordinary methods are clearer. Keep Application Service interfaces and repository interfaces.
- Review backend changes at the source level and provide manual verification steps. Run restore, build, test, database, migration, or runtime verification commands only with the developer's explicit authorization. Report the evidence and any verification limits separately.
