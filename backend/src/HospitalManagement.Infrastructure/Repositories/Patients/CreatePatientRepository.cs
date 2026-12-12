using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Domain.Patients.Aggregates;
using HospitalManagement.Infrastructure.Persistence.Context;

namespace HospitalManagement.Infrastructure.Repositories.Patients;

internal sealed class CreatePatientRepository : ICreatePatientRepository
{
    private readonly HospitalManagementDbContext _dbContext;

    public CreatePatientRepository(
        HospitalManagementDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task AddAsync(
        Patient patient,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(patient);

        _dbContext.Patients.Add(patient);

        return Task.CompletedTask;
    }
}