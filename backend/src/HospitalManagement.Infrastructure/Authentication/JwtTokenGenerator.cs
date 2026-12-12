using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

using HospitalManagement.Application.Abstractions.Security;
using HospitalManagement.Domain.UserAccounts.Aggregates;

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace HospitalManagement.Infrastructure.Authentication;

public sealed class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly JwtSettings _jwtSettings;

    public JwtTokenGenerator(IOptions<JwtSettings> jwtOptions)
    {
        _jwtSettings = jwtOptions.Value;

        if (string.IsNullOrWhiteSpace(_jwtSettings.Issuer))
        {
            throw new InvalidOperationException(
                "JWT Issuer is not configured.");
        }

        if (string.IsNullOrWhiteSpace(_jwtSettings.Audience))
        {
            throw new InvalidOperationException(
                "JWT Audience is not configured.");
        }

        if (string.IsNullOrWhiteSpace(_jwtSettings.SecretKey))
        {
            throw new InvalidOperationException(
                "JWT SecretKey is not configured.");
        }

        if (Encoding.UTF8.GetByteCount(_jwtSettings.SecretKey) < 32)
        {
            throw new InvalidOperationException(
                "JWT SecretKey must contain at least 32 bytes.");
        }

        if (_jwtSettings.AccessTokenExpirationMinutes <= 0)
        {
            throw new InvalidOperationException(
                "JWT access token expiration must be greater than zero.");
        }
    }
    public int AccessTokenExpirationSeconds => checked(_jwtSettings.AccessTokenExpirationMinutes * 60);

    public string GenerateAccessToken(
        UserAccount userAccount,
        Guid sessionId)
    {
        ArgumentNullException.ThrowIfNull(userAccount);

        if (sessionId == Guid.Empty)
        {
            throw new ArgumentException(
                "Session ID cannot be empty.",
                nameof(sessionId));
        }

        var claims = new List<Claim>
        {
            new(
                JwtRegisteredClaimNames.Sub,
                userAccount.Id.ToString()),

            new(
                JwtRegisteredClaimNames.Email,
                userAccount.Email.Value),

            new(
                ClaimTypes.NameIdentifier,
                userAccount.Id.ToString()),

            new(
                ClaimTypes.Email,
                userAccount.Email.Value),

            new(
                ClaimTypes.Role,
                userAccount.Role.ToString()),

            new(
                JwtRegisteredClaimNames.Jti,
                Guid.NewGuid().ToString()),

            // Identifies the login session / refresh-token family.
            new(
                "sid",
                sessionId.ToString())
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var issuedAt = DateTime.UtcNow;

        var expiresAt = issuedAt.AddMinutes(
            _jwtSettings.AccessTokenExpirationMinutes);

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            notBefore: issuedAt,
            expires: expiresAt,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}