using HospitalManagement.Application.Features.Patients.DTO.Responses;

namespace HospitalManagement.Application.Features.Patients.Interfaces;

public interface IPatientDirectoryService
{
    Task<PatientDirectoryPage> ListAsync(string? search, int page, CancellationToken cancellationToken);
}
