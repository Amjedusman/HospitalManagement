using HospitalManagement.Application.Features.Appointments.DTO.Responses;

namespace HospitalManagement.Application.Features.Appointments.Interfaces;

public interface IAppointmentCancellationService
{
    Task<AppointmentCancellationResult> CancelAsync(Guid accountId, Guid appointmentId, CancellationToken cancellationToken);
}
