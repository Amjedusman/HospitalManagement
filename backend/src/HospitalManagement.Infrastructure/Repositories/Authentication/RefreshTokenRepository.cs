using HospitalManagement.Application.Abstractions.Persistence.Models;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;

using HospitalManagement.Infrastructure.Persistence.Context;
using HospitalManagement.Infrastructure.Persistence.Entities;

using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Repositories.Authentication;

internal sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly HospitalManagementDbContext _dbContext;

    public RefreshTokenRepository(HospitalManagementDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<RefreshTokenData?> GetByTokenHashForUpdateAsync(
        string tokenHash,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);

        if (_dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("A refresh-token family lock requires a transaction.");
        }

        var familyId = await _dbContext.RefreshTokens
            .Where(token => token.TokenHash == tokenHash)
            .Select(token => (Guid?)token.FamilyId)
            .SingleOrDefaultAsync(cancellationToken);

        if (familyId is null)
        {
            return null;
        }

        // The family stays the same across rotation. Read token state after acquiring the lock.
        await _dbContext.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({familyId.Value.ToString("D")}, 0))",
            cancellationToken);

        return await _dbContext.RefreshTokens
            .AsNoTracking()
            .Where(token => token.TokenHash == tokenHash)
            .Select(token => new RefreshTokenData(
                token.Id,
                token.UserAccountId,
                token.FamilyId,
                token.TokenHash,
                token.CreatedAt,
                token.ExpiresAt,
                token.RevokedAt,
                token.ReplacedByTokenHash))
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddAsync(
        RefreshTokenData refreshToken,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(refreshToken);

        var entity = new RefreshTokenRecord(
            refreshToken.Id,
            refreshToken.UserAccountId,
            refreshToken.FamilyId,
            refreshToken.TokenHash,
            refreshToken.CreatedAt,
            refreshToken.ExpiresAt);

        await _dbContext.RefreshTokens.AddAsync(
            entity,
            cancellationToken);
    }

    public async Task<bool> RevokeAsync(
        string tokenHash,
        DateTimeOffset revokedAt,
        string? replacedByTokenHash = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);

        var updatedRows = await _dbContext.RefreshTokens
            .Where(token =>
                token.TokenHash == tokenHash &&
                token.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(token => token.RevokedAt, revokedAt)
                    .SetProperty(
                        token => token.ReplacedByTokenHash,
                        replacedByTokenHash),
                cancellationToken);

        return updatedRows > 0;
    }

    public async Task<int> RevokeActiveTokensByFamilyIdAsync(
        Guid familyId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken = default)
    {
        if (familyId == Guid.Empty)
        {
            throw new ArgumentException(
                "Token family ID cannot be empty.",
                nameof(familyId));
        }

        return await _dbContext.RefreshTokens
            .Where(token =>
                token.FamilyId == familyId &&
                token.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    token => token.RevokedAt,
                    revokedAt),
                cancellationToken);
    }

    public async Task<bool> HasActiveTokenInFamilyAsync(
        Guid familyId,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        if (familyId == Guid.Empty)
        {
            return false;
        }

        return await _dbContext.RefreshTokens
            .AsNoTracking()
            .AnyAsync(
                token =>
                    token.FamilyId == familyId &&
                    token.RevokedAt == null &&
                    token.ExpiresAt > now,
                cancellationToken);
    }
}
