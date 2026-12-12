using HospitalManagement.Domain.HealthcareProfessionals.Nurses.Aggregates;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface ICreateNurseRepository
{
    Task AddAsync(
        Nurse nurse,
        CancellationToken cancellationToken = default);
}