using HospitalManagement.Domain.Administrators.Aggregates;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface ICreateAdministratorRepository
{
    Task AddAsync(
        Administrator administrator,
        CancellationToken cancellationToken = default);
}