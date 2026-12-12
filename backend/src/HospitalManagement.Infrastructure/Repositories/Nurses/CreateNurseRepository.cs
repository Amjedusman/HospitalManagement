using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Domain.HealthcareProfessionals.Nurses.Aggregates;
using HospitalManagement.Infrastructure.Persistence.Context;

namespace HospitalManagement.Infrastructure.Repositories.Nurses;

internal sealed class CreateNurseRepository : ICreateNurseRepository
{
    private readonly HospitalManagementDbContext _dbContext;

    public CreateNurseRepository(
        HospitalManagementDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task AddAsync(
        Nurse nurse,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(nurse);

        _dbContext.Nurses.Add(nurse);

        return Task.CompletedTask;
    }
}