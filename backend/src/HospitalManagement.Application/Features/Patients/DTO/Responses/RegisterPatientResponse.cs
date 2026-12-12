namespace HospitalManagement.Application.Features.Patients.DTO.Responses;

public sealed record RegisterPatientResponse
{
    public Guid PatientId { get; init; }

    public Guid UserAccountId { get; init; }

    public string AccountEmail { get; init; } = string.Empty;

    public string Role { get; init; } = string.Empty;

    public string FullName { get; init; } = string.Empty;

    public DateOnly DateOfBirth { get; init; }

    public DateTimeOffset RegisteredAt { get; init; }
}