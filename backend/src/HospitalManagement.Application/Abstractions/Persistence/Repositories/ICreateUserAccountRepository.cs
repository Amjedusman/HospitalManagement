using HospitalManagement.Domain.UserAccounts.Aggregates;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface ICreateUserAccountRepository
{
    Task AddAsync(
        UserAccount userAccount,
        CancellationToken cancellationToken = default);
}