namespace HospitalManagement.Application.Features.Nurses.DTO.Responses;

public sealed record RegisterNurseResponse
{
    public Guid NurseId { get; init; }

    public Guid UserAccountId { get; init; }

    public string AccountEmail { get; init; } = string.Empty;

    public string Role { get; init; } = string.Empty;

    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public DateTimeOffset CreatedAt { get; init; }
    public IReadOnlyList<Guid> FacilityIds { get; init; } = [];
}
