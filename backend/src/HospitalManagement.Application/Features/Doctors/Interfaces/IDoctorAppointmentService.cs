using HospitalManagement.Application.Features.Doctors.DTO.Responses;

namespace HospitalManagement.Application.Features.Doctors.Interfaces;

public interface IDoctorAppointmentService
{
    Task<DoctorAppointmentResult> ListUpcomingAsync(Guid accountId, int page, CancellationToken cancellationToken);
}
