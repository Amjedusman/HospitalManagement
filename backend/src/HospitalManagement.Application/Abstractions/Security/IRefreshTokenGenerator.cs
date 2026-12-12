
namespace HospitalManagement.Application.Abstractions.Security;

public interface IRefreshTokenGenerator
{
    int ExpirationDays { get; }
    /// <summary>
    /// Generates a cryptographically secure, URL-safe refresh token.
    /// </summary>
    string GenerateToken();

    /// <summary>
    /// Returns the SHA-256 hexadecimal hash of a refresh token.
    /// </summary>
    string HashToken(string token);
}
