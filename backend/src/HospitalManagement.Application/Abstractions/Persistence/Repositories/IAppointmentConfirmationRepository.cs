using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Domain.Appointments.Aggregates;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface IAppointmentConfirmationRepository
{
    Task<Appointment?> FindOwnedAppointmentAsync(Guid patientId, Guid appointmentId, CancellationToken cancellationToken);
    Task<Appointment?> FindOwnedAppointmentForUpdateAsync(Guid patientId, Guid appointmentId, CancellationToken cancellationToken);
    Task<Appointment?> FindLinkedAsync(Guid requestId, CancellationToken cancellationToken);
    Task<ProposalSlotSummary> ReadSlotAsync(Guid facilityId, Guid? doctorId, Guid? nurseId, Guid? roomId,
        DateTimeOffset start, DateTimeOffset end, CancellationToken cancellationToken);
    Task<AppointmentProposalResponse?> RecoverConfirmationAsync(Guid patientId, Guid requestId, CancellationToken cancellationToken);
}
