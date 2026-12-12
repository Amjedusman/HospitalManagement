using HospitalManagement.Application.Features.Triage.DTO.Responses;

namespace HospitalManagement.Application.Features.Triage.Interfaces;

public interface IProcessTriageService
{
    Task<TriageResponse> ProcessAsync(Guid accountId, Guid requestId, CancellationToken cancellationToken);
}
