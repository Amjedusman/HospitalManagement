
using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Models;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Abstractions.Security;

using HospitalManagement.Application.Features.Authentication.DTOs.Requests;
using HospitalManagement.Application.Features.Authentication.DTOs.Responses;
using HospitalManagement.Application.Features.Authentication.Interfaces;
using HospitalManagement.Domain.UserAccounts.Aggregates;

using HospitalManagement.Domain.UserAccounts.ValueObjects;

namespace HospitalManagement.Application.Features.Authentication.Services;

public sealed class AuthService : IAuthService
{
    private readonly IAuthRepository _authRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly IRefreshTokenGenerator _refreshTokenGenerator;
    private readonly IUnitOfWork _unitOfWork;

    public AuthService(
        IAuthRepository authRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        IRefreshTokenGenerator refreshTokenGenerator,
        IUnitOfWork unitOfWork)
    {
        _authRepository = authRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _refreshTokenGenerator = refreshTokenGenerator;
        _unitOfWork = unitOfWork;
    }

    public async Task<AuthenticationResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            throw new UnauthorizedAccessException(
                "Invalid email or password.");
        }

        var email = new EmailAddress(request.Email);

        var userAccount = await _authRepository.GetByEmailAsync(
            email,
            cancellationToken);

        if (userAccount is null || !userAccount.IsActive)
        {
            throw new UnauthorizedAccessException(
                "Invalid email or password.");
        }

        var isPasswordValid = _passwordHasher.VerifyPassword(
            userAccount.PasswordHash,
            request.Password);

        if (!isPasswordValid)
        {
            throw new UnauthorizedAccessException(
                "Invalid email or password.");
        }

        var now = DateTimeOffset.UtcNow;

        // Every login creates a separate session.
        var familyId = Guid.NewGuid();

        var accessToken = _jwtTokenGenerator.GenerateAccessToken(
            userAccount,
            familyId);

        var refreshToken = _refreshTokenGenerator.GenerateToken();

        var refreshTokenHash = _refreshTokenGenerator.HashToken(
            refreshToken);

        var refreshTokenExpiresAt = now.AddDays(
            _refreshTokenGenerator.ExpirationDays);

        var refreshTokenData = new RefreshTokenData(
            Id: Guid.NewGuid(),
            UserAccountId: userAccount.Id,
            FamilyId: familyId,
            TokenHash: refreshTokenHash,
            CreatedAt: now,
            ExpiresAt: refreshTokenExpiresAt,
            RevokedAt: null,
            ReplacedByTokenHash: null);

        await _refreshTokenRepository.AddAsync(
            refreshTokenData,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return CreateAuthenticationResult(
            userAccount,
            accessToken,
            refreshToken,
            refreshTokenExpiresAt);
    }

    public async Task<AuthenticationResult> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(refreshToken);

        var currentTokenHash = _refreshTokenGenerator.HashToken(
            refreshToken);

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            var currentToken =
                await _refreshTokenRepository.GetByTokenHashForUpdateAsync(
                    currentTokenHash,
                    cancellationToken);

            if (currentToken is null)
            {
                throw new UnauthorizedAccessException(
                    "Invalid refresh token.");
            }

            var now = DateTimeOffset.UtcNow;

            // A revoked token being presented again indicates reuse.
            if (currentToken.RevokedAt.HasValue)
            {
                await _refreshTokenRepository.RevokeActiveTokensByFamilyIdAsync(
                    currentToken.FamilyId,
                    now,
                    cancellationToken);

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);

                throw new UnauthorizedAccessException(
                    "Refresh token reuse detected. Please log in again.");
            }

            if (currentToken.ExpiresAt <= now)
            {
                await _refreshTokenRepository.RevokeAsync(
                    currentTokenHash,
                    now,
                    cancellationToken: cancellationToken);

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);

                throw new UnauthorizedAccessException(
                    "Refresh token has expired. Please log in again.");
            }

            var userAccount = await _authRepository.GetByIdAsync(
                currentToken.UserAccountId,
                cancellationToken);

            if (userAccount is null || !userAccount.IsActive)
            {
                await _refreshTokenRepository.RevokeActiveTokensByFamilyIdAsync(
                    currentToken.FamilyId,
                    now,
                    cancellationToken);

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);

                throw new UnauthorizedAccessException(
                    "User account is unavailable. Please log in again.");
            }

            var newRefreshToken = _refreshTokenGenerator.GenerateToken();

            var newRefreshTokenHash = _refreshTokenGenerator.HashToken(
                newRefreshToken);

            var newRefreshTokenExpiresAt = now.AddDays(
                _refreshTokenGenerator.ExpirationDays);

            var oldTokenRevoked =
                await _refreshTokenRepository.RevokeAsync(
                    currentTokenHash,
                    now,
                    newRefreshTokenHash,
                    cancellationToken);

            if (!oldTokenRevoked)
            {
                await _refreshTokenRepository.RevokeActiveTokensByFamilyIdAsync(
                    currentToken.FamilyId,
                    now,
                    cancellationToken);

                await _unitOfWork.SaveChangesAsync(cancellationToken);
                await _unitOfWork.CommitTransactionAsync(cancellationToken);

                throw new UnauthorizedAccessException(
                    "Refresh token reuse detected. Please log in again.");
            }

            var newTokenData = new RefreshTokenData(
                Id: Guid.NewGuid(),
                UserAccountId: currentToken.UserAccountId,
                FamilyId: currentToken.FamilyId,
                TokenHash: newRefreshTokenHash,
                CreatedAt: now,
                ExpiresAt: newRefreshTokenExpiresAt,
                RevokedAt: null,
                ReplacedByTokenHash: null);

            await _refreshTokenRepository.AddAsync(
                newTokenData,
                cancellationToken);

            // Preserve the session ID across token rotation.
            var newAccessToken = _jwtTokenGenerator.GenerateAccessToken(
                userAccount,
                currentToken.FamilyId);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            return CreateAuthenticationResult(
                userAccount,
                newAccessToken,
                newRefreshToken,
                newRefreshTokenExpiresAt);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }

    public async Task LogoutAsync(
        string refreshToken,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(refreshToken);

        var tokenHash = _refreshTokenGenerator.HashToken(
            refreshToken);

        await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            // Find the family associated with the supplied refresh token.
            // This also works when the token has already been rotated/revoked.
            var token = await _refreshTokenRepository.GetByTokenHashForUpdateAsync(
                tokenHash,
                cancellationToken);

            if (token is not null)
            {
                // Revoke every active refresh token in this session.
                await _refreshTokenRepository.RevokeActiveTokensByFamilyIdAsync(
                    token.FamilyId,
                    DateTimeOffset.UtcNow,
                    cancellationToken);
            }

            await _unitOfWork.CommitTransactionAsync(cancellationToken);
        }
        catch
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            throw;
        }
    }

    private AuthenticationResult CreateAuthenticationResult(
        UserAccount userAccount,
        string accessToken,
        string refreshToken,
        DateTimeOffset refreshTokenExpiresAt)
    {
        var response = new LoginResponse
        {
            AccessToken = accessToken,
            TokenType = "Bearer",
            ExpiresInSeconds =
                _jwtTokenGenerator.AccessTokenExpirationSeconds,
            UserId = userAccount.Id,
            Email = userAccount.Email.Value,
            Role = userAccount.Role.ToString()
        };

        return new AuthenticationResult(
            response,
            refreshToken,
            refreshTokenExpiresAt);
    }
}
