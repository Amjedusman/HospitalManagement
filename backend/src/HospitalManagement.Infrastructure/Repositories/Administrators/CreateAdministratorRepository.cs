using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Domain.Administrators.Aggregates;
using HospitalManagement.Infrastructure.Persistence.Context;

namespace HospitalManagement.Infrastructure.Repositories.Administrators;

internal sealed class CreateAdministratorRepository : ICreateAdministratorRepository
{
    private readonly HospitalManagementDbContext _dbContext;

    public CreateAdministratorRepository(
        HospitalManagementDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task AddAsync(
        Administrator administrator,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(administrator);

        _dbContext.Administrators.Add(administrator);

        return Task.CompletedTask;
    }
}