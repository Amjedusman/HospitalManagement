
namespace HospitalManagement.Application.Abstractions.Persistence.Models;

/// <summary>
/// Application-facing representation of a persisted refresh token.
/// Does not expose Infrastructure or EF Core types.
/// </summary>
public sealed record RefreshTokenData(
    Guid Id,
    Guid UserAccountId,
    Guid FamilyId,
    string TokenHash,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt,
    DateTimeOffset? RevokedAt,
    string? ReplacedByTokenHash);
