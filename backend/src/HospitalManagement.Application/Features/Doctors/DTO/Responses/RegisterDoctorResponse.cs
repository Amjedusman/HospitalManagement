namespace HospitalManagement.Application.Features.Doctors.DTO.Responses;

public sealed record RegisterDoctorResponse
{
    public Guid DoctorId { get; init; }

    public Guid UserAccountId { get; init; }

    public string AccountEmail { get; init; } = string.Empty;

    public string Role { get; init; } = string.Empty;

    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;
    public string Department { get; init; } = string.Empty;

    public DateTimeOffset CreatedAt { get; init; }
    public IReadOnlyList<Guid> FacilityIds { get; init; } = [];
}
