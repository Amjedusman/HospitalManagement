# Healix frontend

Healix is the patient and workforce portal for the Hospital Management application. It uses React 19, TypeScript, Vite, Tailwind CSS v4, Lucide React, React Router, Axios, and TanStack Query.

## Task and scope

The Healix redesign covers the public pages, sign-in, shared navigation, and the existing Patient, Doctor, Nurse, Staff Member, and Administrator screens. It changes frontend presentation and reuses the appointment history endpoint for the Patient dashboard's latest-request panel. Routes, permissions, request and response contracts, scheduling, and triage policy follow the existing project design.

## Inspect first

Start with `src/main.tsx`, `src/app/router/AppRouter.tsx`, and `src/app/layouts/` to see how the app starts, routes users, and renders pages. Feature folders contain forms, pages, and API calls. `src/services/api/` contains the existing API client and endpoint definitions. The styling migration covered the shared layouts, sign-in form, patient profile and dashboard, appointment requests, and staff and administrator user management.

## Implementation conventions

- Write Tailwind utility classes directly in JSX. Define shared design tokens in `src/styles/main.css` and use the few repeated utility strings in `src/components/uiClasses.ts` for common controls and surfaces.
- Keep component props and state descriptive. Use existing native labels, fieldsets, links, buttons, and tables. Import interface icons from Lucide React and keep meaningful action text visible or available to assistive technology.
- Keep React Router, Axios, and TanStack Query logic in the existing locations. Add a shared component when several screens use the same markup. Keep validation and server decisions out of presentational components.
- Use inline feedback, lists, tables, and counts for the portal's existing data. The mobile navigation drawer uses a native dialog. Facility seeding uses its existing confirmation.

## Developer verification

Run the existing Development API with synthetic accounts. Set the frontend API address using `.env.example` if needed and allow the frontend origin in the API. Use a facility with eligible resources and availability and a visit type with an existing proposal policy for the proposal checks.

```bash
cd frontend
npm ci
npm run build
npm run lint
npm run dev
```

| Area | Steps and expected result |
| --- | --- |
| Public and sign-in | Open the home, sign-in and unknown routes. Check the Healix title and favicon, password visibility, invalid credentials, loading feedback, and successful sign-in. |
| Routing and account | Sign in as each of the five roles. Open its dashboard and direct nested routes, refresh, and use browser history. Try a route belonging to another role, then sign out and refresh. Access remains role-restricted and a protected link reached before sign-in returns to its original destination after sign-in. |
| Patient profile | Open the profile, edit a permitted field, save, and reload. The persisted value appears. Cancel an edit and trigger a validation error to check feedback. |
| Patient requests | Open the dashboard and request list with and without data. Save and resume a draft, use the keyboard to navigate catalogue results, exercise facility and department filters, and submit. Check timeout recovery when a response is delayed and verify history before retrying. |
| Status and proposals | Open a completed, pending, and synthetic emergency request. Check the server-provided status, emergency guidance with 112, and availability feedback. With eligible synthetic offers, accept, reject, and request another slot on separate requests. Reopen each request and confirm its saved outcome. |
| Appointment cancellation | Cancel an eligible confirmed appointment. Check that its status changes to Cancelled and its booked slots are released. Try the same action within 24 hours of a confirmed appointment and verify that it is unavailable. |
| Doctor and Nurse | Verify each dashboard shows its own role and signed-in account, the dashboard link stays within the correct role, and the account menu signs out. |
| Staff Member | Search and paginate the patient directory. Register a synthetic patient, then find the new patient in the directory. Try a duplicate account to check the registration error. |
| Administrator | Open each of the five user categories and an individual detail page. Register one synthetic account for each role, including clinician facility selection. Verify counts, search, pagination, loading, empty results, and retry feedback. |
| Facilities | Open the facility list and detail page. Review doctors, nurses, and rooms. Cancel seed confirmation once, then confirm and check pending feedback, created and skipped slot counts, and an error response. |
| Responsive and accessibility | Check at 320px, 768px, and desktop widths. Use Tab, Shift+Tab, and Escape across navigation and forms. Check focus return from the drawer, collapsed navigation labels, long text, scrollable tables, reduced motion, and status feedback. |

## Completion and verification status

Tailwind and Lucide are configured. Developer verification uses the build, lint, and browser checks above. The repository's former standalone frontend test is retained in Git history.
