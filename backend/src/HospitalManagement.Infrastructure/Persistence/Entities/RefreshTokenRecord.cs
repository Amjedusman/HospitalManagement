
namespace HospitalManagement.Infrastructure.Persistence.Entities;

/// <summary>
/// Persistence record for a refresh token.
/// Only the SHA-256 hash of the token is stored, never the raw token.
/// </summary>
public sealed class RefreshTokenRecord
{
    public Guid Id { get; private set; }

    public Guid UserAccountId { get; private set; }

    /// <summary>
    /// Identifies the rotation family to support refresh-token reuse detection.
    /// </summary>
    public Guid FamilyId { get; private set; }

    /// <summary>
    /// SHA-256 hash of the original refresh token, represented as a hex string.
    /// </summary>
    public string TokenHash { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    /// <summary>
    /// Hash of the replacement token, when this token has been rotated.
    /// </summary>
    public string? ReplacedByTokenHash { get; private set; }

    // Required by Entity Framework Core.
    private RefreshTokenRecord()
    {
    }

    public RefreshTokenRecord(
    Guid id,
    Guid userAccountId,
    Guid familyId,
    string tokenHash,
    DateTimeOffset createdAt,
    DateTimeOffset expiresAt)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Refresh token ID cannot be empty.", nameof(id));

        if (userAccountId == Guid.Empty)
            throw new ArgumentException("User account ID cannot be empty.", nameof(userAccountId));

        if (familyId == Guid.Empty)
            throw new ArgumentException("Token family ID cannot be empty.", nameof(familyId));

        if (string.IsNullOrWhiteSpace(tokenHash) || tokenHash.Length != 64)
            throw new ArgumentException(
                "Token hash must be a 64-character SHA-256 hex string.",
                nameof(tokenHash));

        if (expiresAt <= createdAt)
            throw new ArgumentException(
                "Expiration must be later than creation.",
                nameof(expiresAt));

        Id = id;
        UserAccountId = userAccountId;
        FamilyId = familyId;
        TokenHash = tokenHash;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
    }
    public void Revoke(
        DateTimeOffset revokedAt,
        string? replacedByTokenHash = null)
    {
        if (RevokedAt.HasValue)
            return;

        if (revokedAt < CreatedAt)
            throw new ArgumentException(
                "Revocation time cannot be earlier than creation time.",
                nameof(revokedAt));

        if (replacedByTokenHash is not null &&
            (replacedByTokenHash.Length != 64 ||
             string.IsNullOrWhiteSpace(replacedByTokenHash)))
        {
            throw new ArgumentException(
                "Replacement token hash must be a 64-character SHA-256 hex string.",
                nameof(replacedByTokenHash));
        }

        RevokedAt = revokedAt;
        ReplacedByTokenHash = replacedByTokenHash;
    }
}
