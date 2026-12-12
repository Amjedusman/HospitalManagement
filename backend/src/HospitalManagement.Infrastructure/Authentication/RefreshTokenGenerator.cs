
using System.Security.Cryptography;
using System.Text;

using HospitalManagement.Application.Abstractions.Security;
using Microsoft.Extensions.Options;

namespace HospitalManagement.Infrastructure.Authentication;

internal sealed class RefreshTokenGenerator : IRefreshTokenGenerator
{
    private readonly JwtSettings _settings;

    public RefreshTokenGenerator(IOptions<JwtSettings> options)
    {
        _settings = options.Value;

        if (_settings.RefreshTokenExpirationDays <= 0)
        {
            throw new InvalidOperationException(
                "JWT refresh token expiration must be greater than zero.");
        }
    }
    private const int TokenByteLength = 64;

    public int ExpirationDays => checked(_settings.RefreshTokenExpirationDays);

    public string GenerateToken()
    {
        var randomBytes = RandomNumberGenerator.GetBytes(TokenByteLength);

        var token = Convert.ToBase64String(randomBytes);

        // Convert standard Base64 into URL-safe Base64.
        return token
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    public string HashToken(string token)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(token);

        var tokenBytes = Encoding.UTF8.GetBytes(token);

        var hashBytes = SHA256.HashData(tokenBytes);

        return Convert.ToHexString(hashBytes);
    }
}
