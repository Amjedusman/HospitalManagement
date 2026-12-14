using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface IAppointmentPreferenceRepository
{
    Task<bool> IsProvisionedFacilityAsync(Guid facilityId, CancellationToken cancellationToken);
    Task<IReadOnlyList<AppointmentDoctorOption>> FindDoctorsAsync(Guid facilityId, string department,
        CancellationToken cancellationToken);
    Task<bool> MatchesDoctorAsync(Guid facilityId, string department, Guid doctorId, CancellationToken cancellationToken);
    Task<string?> FindDoctorNameAsync(Guid doctorId, CancellationToken cancellationToken);
    Task<string?> FindFacilityNameAsync(Guid facilityId, CancellationToken cancellationToken);
}
