using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.Scheduling.Availability.Enums;

namespace HospitalManagement.Application.Features.Scheduling.DTO.Requests;

public sealed record SchedulingProvisioningInput(IReadOnlyList<FacilityProvisioningInput> Facilities);

public sealed record FacilityProvisioningInput(
    Guid FacilityId,
    string? TimeZoneId = null,
    IReadOnlyList<WeeklyHoursInput>? WeeklyHours = null,
    IReadOnlyList<VisitType>? SupportedVisitTypes = null,
    IReadOnlyList<DatedHoursInput>? Overrides = null,
    IReadOnlyList<Guid>? DoctorIds = null,
    IReadOnlyList<Guid>? NurseIds = null,
    IReadOnlyList<AvailabilityInput>? Availability = null);

public sealed record OperatingHoursInput(int StartMinute, int EndMinute);
public sealed record WeeklyHoursInput(DayOfWeek Day, int StartMinute, int EndMinute);
public sealed record DatedHoursInput(DateOnly Date, IReadOnlyList<OperatingHoursInput> Intervals);

public sealed record AvailabilityInput(
    AvailabilityResourceType ResourceType, Guid ResourceId, string Start, string End, bool Blocked = false);
