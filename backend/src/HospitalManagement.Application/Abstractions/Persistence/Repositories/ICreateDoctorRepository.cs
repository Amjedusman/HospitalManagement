using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface ICreateDoctorRepository
{
    Task AddAsync(
        Doctor doctor,
        CancellationToken cancellationToken = default);
}