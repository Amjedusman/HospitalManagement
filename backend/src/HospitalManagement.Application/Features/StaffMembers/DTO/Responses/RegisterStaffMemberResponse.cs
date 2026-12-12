namespace HospitalManagement.Application.Features.StaffMembers.DTO.Responses;

public sealed record RegisterStaffMemberResponse
{
    public Guid StaffMemberId { get; init; }

    public Guid UserAccountId { get; init; }

    public string AccountEmail { get; init; } = string.Empty;

    public string UserRole { get; init; } = string.Empty;

    public string StaffRole { get; init; } = string.Empty;

    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public DateTimeOffset CreatedAt { get; init; }
}