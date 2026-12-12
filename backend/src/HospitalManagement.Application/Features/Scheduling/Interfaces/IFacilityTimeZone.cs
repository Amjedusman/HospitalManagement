using HospitalManagement.Domain.Appointments.ValueObjects;
using HospitalManagement.Domain.Scheduling.Facilities.ValueObjects;

namespace HospitalManagement.Application.Features.Scheduling.Interfaces;

public interface IFacilityTimeZone
{
    string? FindCanonicalId(string? timeZoneId);
    bool IsOpen(FacilityOperatingSchedule operatingSchedule, AppointmentSchedule appointment);
    IReadOnlyList<DateTimeOffset> FindOpeningBoundaries(
        FacilityOperatingSchedule operatingSchedule, AppointmentSchedule interval);
}
