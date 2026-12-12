using HospitalManagement.Application.Abstractions.Persistence.Repositories;

using HospitalManagement.Domain.UserAccounts.Aggregates;
using HospitalManagement.Domain.UserAccounts.ValueObjects;

using HospitalManagement.Infrastructure.Persistence.Context;

using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Repositories.Authentication;

internal sealed class AuthRepository : IAuthRepository
{
    private readonly HospitalManagementDbContext _dbContext;

    public AuthRepository(HospitalManagementDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<UserAccount?> GetByEmailAsync(
        EmailAddress email,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(email);

        return await _dbContext.UserAccounts
            .FirstOrDefaultAsync(
                account => account.Email.Value == email.Value,
                cancellationToken);
    }

    public async Task<UserAccount?> GetByIdAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default)
    {
        if (userAccountId == Guid.Empty)
        {
            throw new ArgumentException(
                "User account ID cannot be empty.",
                nameof(userAccountId));
        }

        return await _dbContext.UserAccounts
            .FirstOrDefaultAsync(
                account => account.Id == userAccountId,
                cancellationToken);
    }
}