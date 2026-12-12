using HospitalManagement.Domain.Patients.Aggregates;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface IPatientProfileRepository
{
    Task<Patient?> FindByUserAccountIdAsync(Guid userAccountId, CancellationToken cancellationToken);
}
