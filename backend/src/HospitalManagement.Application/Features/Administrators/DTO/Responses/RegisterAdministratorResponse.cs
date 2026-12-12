namespace HospitalManagement.Application.Features.Administrators.DTO.Responses;

public sealed record RegisterAdministratorResponse
{
    public Guid AdministratorId { get; init; }

    public Guid UserAccountId { get; init; }

    public string AccountEmail { get; init; } = string.Empty;

    public string Role { get; init; } = string.Empty;

    public string FirstName { get; init; } = string.Empty;

    public string LastName { get; init; } = string.Empty;

    public DateTimeOffset CreatedAt { get; init; }
}