using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Domain.UserAccounts.Aggregates;
using HospitalManagement.Infrastructure.Persistence.Context;

namespace HospitalManagement.Infrastructure.Repositories.UserAccounts;

internal sealed class CreateUserAccountRepository : ICreateUserAccountRepository
{
    private readonly HospitalManagementDbContext _dbContext;

    public CreateUserAccountRepository(
        HospitalManagementDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task AddAsync(
        UserAccount userAccount,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(userAccount);

        _dbContext.UserAccounts.Add(userAccount);

        return Task.CompletedTask;
    }
}