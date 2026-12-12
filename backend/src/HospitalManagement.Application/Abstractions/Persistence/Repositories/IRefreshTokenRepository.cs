
using HospitalManagement.Application.Abstractions.Persistence.Models;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface IRefreshTokenRepository
{
    // Requires a unit-of-work transaction. Serializes writes to the token family.
    Task<RefreshTokenData?> GetByTokenHashForUpdateAsync(
        string tokenHash,
        CancellationToken cancellationToken = default);

    Task AddAsync(
        RefreshTokenData refreshToken,
        CancellationToken cancellationToken = default);

    Task<bool> RevokeAsync(
        string tokenHash,
        DateTimeOffset revokedAt,
        string? replacedByTokenHash = null,
        CancellationToken cancellationToken = default);

    Task<int> RevokeActiveTokensByFamilyIdAsync(
        Guid familyId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken = default);

    Task<bool> HasActiveTokenInFamilyAsync(
        Guid familyId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default);
}
