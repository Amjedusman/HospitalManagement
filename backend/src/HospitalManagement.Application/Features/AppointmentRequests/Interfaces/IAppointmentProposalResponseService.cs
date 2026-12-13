using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;

namespace HospitalManagement.Application.Features.AppointmentRequests.Interfaces;

public interface IAppointmentProposalResponseService
{
    Task<ProposalResponseResult> AcceptAsync(Guid accountId, Guid requestId, CancellationToken cancellationToken);
    Task<ProposalResponseResult> RejectAsync(Guid accountId, Guid requestId, string? reason, CancellationToken cancellationToken);
    Task<ProposalResponseResult> RequestAnotherSlotAsync(Guid accountId, Guid requestId, CancellationToken cancellationToken);
}
