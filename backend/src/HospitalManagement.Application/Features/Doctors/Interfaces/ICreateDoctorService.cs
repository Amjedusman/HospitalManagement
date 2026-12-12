using HospitalManagement.Application.Features.Doctors.DTO.Requests;
using HospitalManagement.Application.Features.Doctors.DTO.Responses;

namespace HospitalManagement.Application.Features.Doctors.Interfaces;

public interface ICreateDoctorService
{
    Task<RegisterDoctorResponse> RegisterAsync(
        RegisterDoctorRequest request,
        CancellationToken cancellationToken = default);
}