# Frontend-Specific Instructions

Follow the [root instructions](../AGENTS.md) and its documentation authority order. Read the relevant [requirements](../docs/requirements/PatientPortalRequirement.md), [architecture](../docs/architecture/Architecture.md), and [progress](../docs/implementation/Project_So_Far.md) before changing this scope.

- Use the existing React and TypeScript feature structure and SCSS. Reuse the [Axios client](src/services/api/apiClient.ts), shared components, and TanStack Query where established.
- Preserve the [authentication context](src/features/auth/context/AuthContext.tsx) and [role-protected routing](src/app/router/AppRouter.tsx) for Patient, Doctor, Nurse, StaffMember, and Administrator. Keep the access token in memory, use the API's refresh cookie flow, and preserve logout and session cleanup.
- Use verified backend contracts and handle loading, success, and errors. Follow backend authorization and data ownership constraints. Keep decisions about clinical urgency and workflow in .NET.
- For frontend code changes, run `npm run build` and `npm run lint` from this directory. Report browser verification separately from build and lint results.
