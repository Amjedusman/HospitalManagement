# Healix backend

The solution contains the Domain, Application, Infrastructure, and API projects.

## Developer verification

From the repository root, build the backend.

```powershell
cd backend
dotnet build HospitalManagement.sln -c Release
```

Use the existing Development configuration and synthetic accounts to verify sign-in, triage, proposal generation, appointment confirmation, and cancellation. Confirm that another patient cannot cancel an appointment they do not own. See the [manual smoke checklist](../docs/implementation/Project_So_Far.md#current-developer-verification) for the expected results.
