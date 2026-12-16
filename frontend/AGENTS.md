# Frontend-Specific Instructions

Follow the [root instructions](../AGENTS.md) and its documentation authority order. Read the relevant [requirements](../docs/requirements/PatientPortalRequirement.md), [architecture](../docs/architecture/Architecture.md), and [progress](../docs/implementation/Project_So_Far.md) before changing this scope.

- Use the existing React and TypeScript feature structure, Tailwind CSS v4, and Lucide React. Write complete utility classes in TSX and keep shared theme tokens in [main.css](src/styles/main.css). Reuse the [Axios client](src/services/api/apiClient.ts), shared components, and TanStack Query where established.
- Keep JSX readable with descriptive names, semantic HTML, and straightforward props. Extract components for repeated markup or behavior. Keep validation, authentication, and API calls in their existing feature or service files.
- Preserve the [authentication context](src/features/auth/context/AuthContext.tsx) and [role-protected routing](src/app/router/AppRouter.tsx) for Patient, Doctor, Nurse, StaffMember, and Administrator. Keep the access token in memory, use the API's refresh cookie flow, and preserve logout and session cleanup.
- Use verified backend contracts and handle loading, success, and errors. Follow backend authorization and data ownership constraints. Keep decisions about clinical urgency and workflow in .NET.
- Follow the root verification restrictions. Provide the developer with the relevant build, lint, and manual checks. Report source review separately from build, lint, and browser results.
