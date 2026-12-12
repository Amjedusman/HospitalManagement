using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Domain.Patients.Aggregates;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Repositories.Patients;

internal sealed class PatientProfileRepository(HospitalManagementDbContext dbContext)
    : IPatientProfileRepository
{
    public Task<Patient?> FindByUserAccountIdAsync(Guid userAccountId, CancellationToken cancellationToken) =>
        dbContext.Patients.SingleOrDefaultAsync(patient => patient.UserAccountId == userAccountId, cancellationToken);
}
