using HospitalManagement.Domain.UserAccounts.Aggregates;
using HospitalManagement.Domain.UserAccounts.ValueObjects;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface IAuthRepository
{
    Task<UserAccount?> GetByEmailAsync(
        EmailAddress email,
        CancellationToken cancellationToken = default);

     Task<UserAccount?> GetByIdAsync(
        Guid userAccountId,
        CancellationToken cancellationToken = default);
}