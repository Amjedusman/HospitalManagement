using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface IAppointmentPreferenceRepository
{
    Task<AppointmentRequestPreferenceOptions> GetOptionsAsync(CancellationToken cancellationToken);
}
