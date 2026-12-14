using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Application.Features.Scheduling.DTO.Responses;

namespace HospitalManagement.Application.Features.Scheduling.Interfaces;

public interface ISchedulingProvisioningService
{
    Task<FacilityDetails?> FindFacilityAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<FacilityDoctor>?> ListDoctorsAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<FacilityNurse>?> ListNursesAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<FacilityRoom>?> ListRoomsAsync(Guid id, CancellationToken ct);
    Task<SeedAvailabilityResult?> SeedAsync(Guid id, CancellationToken ct);
    Task ImportAsync(SchedulingProvisioningInput input, CancellationToken cancellationToken);
}
