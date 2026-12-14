using HospitalManagement.Application.Features.Scheduling.DTO.Responses;

namespace HospitalManagement.Application.Features.Scheduling.Interfaces;

public interface IClinicianFacilityService
{
    Task<IReadOnlyList<FacilityOption>> ListAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<Guid>> ValidateAndLockAsync(IReadOnlyList<Guid>? facilityIds, CancellationToken cancellationToken);
    void AssignDoctor(Guid doctorId, IReadOnlyList<Guid> facilityIds);
    void AssignNurse(Guid nurseId, IReadOnlyList<Guid> facilityIds);
}
