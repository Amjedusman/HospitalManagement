namespace HospitalManagement.Application.Features.Patients.DTO.Requests;

public sealed record RegisterPatientRequest
{
    public required AccountRegistrationRequest Account { get; init; }

    public required PatientDemographicsRequest Demographics { get; init; }

    public required PatientContactInformationRequest ContactInformation { get; init; }

    public EmergencyContactRequest? EmergencyContact { get; init; }
}

public sealed record AccountRegistrationRequest
{
    public required string Email { get; init; }

    public required string Password { get; init; }
}

public sealed record PatientDemographicsRequest
{
    public required string FirstName { get; init; }

    public required string LastName { get; init; }

    public required DateOnly DateOfBirth { get; init; }
}

public sealed record PatientContactInformationRequest
{
    public required string PhoneNumber { get; init; }

    // Address is optional during registration.
    public AddressRequest? Address { get; init; }
}

public sealed record AddressRequest
{
    public required string Street { get; init; }

    public required string City { get; init; }

    public string State { get; init; } = string.Empty;

    public string PostalCode { get; init; } = string.Empty;

    public required string Country { get; init; }
}

public sealed record EmergencyContactRequest
{
    public required string Name { get; init; }

    public required string Relationship { get; init; }

    public required string PhoneNumber { get; init; }
}