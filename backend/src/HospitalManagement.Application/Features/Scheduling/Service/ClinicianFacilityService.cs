using System.ComponentModel.DataAnnotations;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.Scheduling.DTO.Responses;
using HospitalManagement.Application.Features.Scheduling.Interfaces;
using HospitalManagement.Domain.Scheduling.Facilities.Entities;

namespace HospitalManagement.Application.Features.Scheduling.Services;

internal sealed class ClinicianFacilityService(ISchedulingRepository repository) : IClinicianFacilityService
{
    public Task<IReadOnlyList<FacilityOption>> ListAsync(CancellationToken cancellationToken) =>
        repository.ListProvisionedFacilitiesAsync(cancellationToken);

    public async Task<IReadOnlyList<Guid>> ValidateAndLockAsync(
        IReadOnlyList<Guid>? facilityIds, CancellationToken cancellationToken)
    {
        if (facilityIds is not { Count: > 0 } || facilityIds.Contains(Guid.Empty))
            throw new ValidationException("Select at least one facility and provide valid facility IDs.");

        if (facilityIds.Distinct().Count() != facilityIds.Count)
            throw new ValidationException("Select each facility only once.");

        var ids = facilityIds.Order().ToArray();
        await repository.AcquireProvisioningLocksAsync(ids, [], cancellationToken);
        var provisioned = await repository.ListProvisionedFacilitiesAsync(cancellationToken);
        var eligible = provisioned.Select(facility => facility.Id).ToHashSet();
        if (ids.Any(id => !eligible.Contains(id)))
            throw new ValidationException("Select facilities that exist and have an operating policy.");

        return ids;
    }

    public void AssignDoctor(Guid doctorId, IReadOnlyList<Guid> facilityIds)
    {
        foreach (var facilityId in facilityIds)
            repository.AddDoctorAssignment(new DoctorFacilityAssignment(facilityId, doctorId));
    }

    public void AssignNurse(Guid nurseId, IReadOnlyList<Guid> facilityIds)
    {
        foreach (var facilityId in facilityIds)
            repository.AddNurseAssignment(new NurseFacilityAssignment(facilityId, nurseId));
    }
}
