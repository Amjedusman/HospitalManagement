using HospitalManagement.Domain.Patients.Aggregates;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface ICreatePatientRepository
{
    Task AddAsync(
        Patient patient,
        CancellationToken cancellationToken = default);
}