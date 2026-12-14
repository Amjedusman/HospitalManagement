using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;

namespace HospitalManagement.Application.Features.AppointmentRequests.Interfaces;

public interface IAppointmentProposalService
{
    Task BeginAttemptAsync(Guid accountId, Guid requestId, Guid attemptId, CancellationToken cancellationToken);
    Task<bool> EndInterruptedAttemptAsync(Guid accountId, Guid requestId, Guid attemptId, CancellationToken cancellationToken);
    Task<AppointmentProposalGenerationResult> GenerateAsync(
        Guid accountId, Guid requestId, CancellationToken cancellationToken, Guid? attemptId = null);
}
