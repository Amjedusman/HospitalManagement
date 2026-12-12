using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;

namespace HospitalManagement.Application.Features.AppointmentRequests.Interfaces;

public interface IAppointmentProposalService
{
    Task<AppointmentProposalGenerationResult> GenerateAsync(
        Guid accountId, Guid requestId, CancellationToken cancellationToken);
}
