namespace HospitalManagement.Application.Features.StaffMembers.DTO.Requests;

public sealed record RegisterStaffMemberRequest
{
    public required StaffAccountRegistrationRequest Account { get; init; }

    public required StaffMemberRegistrationDetailsRequest StaffMember { get; init; }
}

public sealed record StaffAccountRegistrationRequest
{
    public required string Email { get; init; }

    public required string Password { get; init; }
}

public sealed record StaffMemberRegistrationDetailsRequest
{
    public required string FirstName { get; init; }

    public required string LastName { get; init; }

    // Example: Receptionist, BillingStaff, InsuranceVerifier
    public required string StaffRole { get; init; }
}