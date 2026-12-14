using HospitalManagement.Application.Features.Patients.DTO.Responses;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface IPatientDirectoryRepository
{
    Task<PatientDirectoryPage> ListAsync(string search, int page, CancellationToken cancellationToken);
}
