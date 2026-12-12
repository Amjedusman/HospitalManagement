using HospitalManagement.Application.Features.Administrators.DTO.Requests;
using HospitalManagement.Application.Features.Administrators.DTO.Responses;

namespace HospitalManagement.Application.Features.Administrators.Interfaces;

public interface ICreateAdministratorService
{
    Task<RegisterAdministratorResponse> RegisterAsync(
        RegisterAdministratorRequest request,
        CancellationToken cancellationToken = default);
}