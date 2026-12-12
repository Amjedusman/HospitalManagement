using HospitalManagement.Domain.UserAccounts.Aggregates;

namespace HospitalManagement.Application.Abstractions.Security;

public interface IJwtTokenGenerator
{
    int AccessTokenExpirationSeconds { get; }
    string GenerateAccessToken(UserAccount userAccount, Guid sessionId);
}