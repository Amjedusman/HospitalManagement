namespace HospitalManagement.Application.Features.Administrators.DTO.Requests;

public sealed record RegisterAdministratorRequest
{
    public required AdministratorAccountRegistrationRequest Account { get; init; }

    public required AdministratorRegistrationDetailsRequest Administrator { get; init; }
}

public sealed record AdministratorAccountRegistrationRequest
{
    public required string Email { get; init; }

    public required string Password { get; init; }
}

public sealed record AdministratorRegistrationDetailsRequest
{
    public required string FirstName { get; init; }

    public required string LastName { get; init; }
}