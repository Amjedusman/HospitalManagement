namespace HospitalManagement.Application.Features.Nurses.DTO.Requests;

public sealed record RegisterNurseRequest
{
    public required NurseAccountRegistrationRequest Account { get; init; }

    public required NurseRegistrationDetailsRequest Nurse { get; init; }
}

public sealed record NurseAccountRegistrationRequest
{
    public required string Email { get; init; }

    public required string Password { get; init; }
}

public sealed record NurseRegistrationDetailsRequest
{
    public required string FirstName { get; init; }

    public required string LastName { get; init; }
    public IReadOnlyList<Guid>? FacilityIds { get; init; }
}
