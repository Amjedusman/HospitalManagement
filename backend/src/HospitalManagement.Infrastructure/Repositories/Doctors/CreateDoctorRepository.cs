using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;
using HospitalManagement.Infrastructure.Persistence.Context;

namespace HospitalManagement.Infrastructure.Repositories.Doctors;

internal sealed class CreateDoctorRepository : ICreateDoctorRepository
{
    private readonly HospitalManagementDbContext _dbContext;

    public CreateDoctorRepository(
        HospitalManagementDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task AddAsync(
        Doctor doctor,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(doctor);

        _dbContext.Doctors.Add(doctor);

        return Task.CompletedTask;
    }
}