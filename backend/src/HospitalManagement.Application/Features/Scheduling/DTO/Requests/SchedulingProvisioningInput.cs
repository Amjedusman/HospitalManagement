using HospitalManagement.Domain.Scheduling.Availability.Enums;

namespace HospitalManagement.Application.Features.Scheduling.DTO.Requests;

public sealed record SchedulingProvisioningInput(IReadOnlyList<FacilityProvisioningInput> Facilities);

public sealed record FacilityProvisioningInput(
    Guid FacilityId,
    IReadOnlyList<Guid>? DoctorIds = null,
    IReadOnlyList<Guid>? NurseIds = null,
    IReadOnlyList<AvailabilityInput>? Availability = null);

public sealed record AvailabilityInput(
    AvailabilityResourceType ResourceType, Guid ResourceId, string Start, string End, bool Blocked = false);
