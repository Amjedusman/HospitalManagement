using HospitalManagement.Application.Features.Nurses.DTO.Requests;
using HospitalManagement.Application.Features.Nurses.DTO.Responses;

namespace HospitalManagement.Application.Features.Nurses.Interfaces;

public interface ICreateNurseService
{
    Task<RegisterNurseResponse> RegisterAsync(
        RegisterNurseRequest request,
        CancellationToken cancellationToken = default);
}