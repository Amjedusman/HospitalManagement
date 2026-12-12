using HospitalManagement.Application.Features.Patients.DTO.Requests;
using HospitalManagement.Application.Features.Patients.DTO.Responses;

namespace HospitalManagement.Application.Features.Patients.Interfaces;

public interface IPatientProfileService
{
    Task<PatientProfileResponse?> GetAsync(Guid userAccountId, CancellationToken cancellationToken);

    Task<PatientProfileResponse?> UpdateAsync(
        Guid userAccountId, UpdatePatientProfileRequest request, CancellationToken cancellationToken);
}
