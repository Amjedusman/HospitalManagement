namespace HospitalManagement.Application.Features.Patients.DTO.Responses;

public sealed record PatientDirectoryItem(
    Guid PatientId, string FirstName, string LastName, string Email, DateTimeOffset RegisteredAt);

public sealed record PatientDirectoryPage(
    IReadOnlyList<PatientDirectoryItem> Items, int Page, bool HasMore, int TotalCount);
