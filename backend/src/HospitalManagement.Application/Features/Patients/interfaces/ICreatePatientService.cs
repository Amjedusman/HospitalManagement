using HospitalManagement.Application.Features.Patients.DTO.Requests;
using HospitalManagement.Application.Features.Patients.DTO.Responses;

namespace HospitalManagement.Application.Features.Patients.Interfaces;

public interface ICreatePatientService
{
    Task<RegisterPatientResponse> RegisterAsync(
        RegisterPatientRequest request,
        CancellationToken cancellationToken = default);
}