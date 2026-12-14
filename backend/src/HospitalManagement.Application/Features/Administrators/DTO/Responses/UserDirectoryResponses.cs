using System.Text.Json.Serialization;
using HospitalManagement.Domain.UserAccounts.Enums;

namespace HospitalManagement.Application.Features.Administrators.DTO.Responses;

public sealed record UserDirectoryItem
{
    public Guid UserId { get; init; }
    public Guid? ProfileId { get; init; }
    public string? FirstName { get; init; }
    public string? LastName { get; init; }
    public required string Email { get; init; }

    [JsonConverter(typeof(JsonStringEnumConverter<UserRole>))]
    public UserRole Role { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
    public string? Department { get; init; }
    public string? StaffRole { get; init; }
}

public sealed record UserDirectoryCounts(int Patients, int Doctors, int Nurses, int StaffMembers, int Administrators)
{
    public int Total => Patients + Doctors + Nurses + StaffMembers + Administrators;
}

public sealed record UserDirectoryPage(
    IReadOnlyList<UserDirectoryItem> Items, int Page, bool HasMore, UserDirectoryCounts Counts);

public sealed record UserDirectoryDetails(UserDirectoryItem User, DateOnly? DateOfBirth, string? PhoneNumber);
