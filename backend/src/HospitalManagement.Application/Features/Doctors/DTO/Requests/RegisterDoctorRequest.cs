using System.ComponentModel.DataAnnotations;

namespace HospitalManagement.Application.Features.Doctors.DTO.Requests;

public sealed record RegisterDoctorRequest
{
    public required AccountRegistrationRequest Account { get; init; }

    public required DoctorRegistrationDetailsRequest Doctor { get; init; }
}

public sealed record AccountRegistrationRequest
{
    public required string Email { get; init; }

    public required string Password { get; init; }
}

public sealed record DoctorRegistrationDetailsRequest
{
    public required string FirstName { get; init; }

    public required string LastName { get; init; }

    [Required]
    public required string Department { get; init; }
    public IReadOnlyList<Guid>? FacilityIds { get; init; }
}
