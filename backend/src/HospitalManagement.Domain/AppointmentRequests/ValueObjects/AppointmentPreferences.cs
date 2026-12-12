using HospitalManagement.Domain.AppointmentRequests.Enums;

namespace HospitalManagement.Domain.AppointmentRequests.ValueObjects;

public sealed record AppointmentPreferences
{
    public DateOnly? EarliestDate { get; }
    public DateOnly? LatestDate { get; }
    public PreferredTimeOfDay PreferredTimeOfDay { get; }
    public Guid? PreferredDoctorId { get; }
    public Guid? PreferredFacilityId { get; }

    public AppointmentPreferences(
        DateOnly? earliestDate = null,
        DateOnly? latestDate = null,
        PreferredTimeOfDay preferredTimeOfDay = PreferredTimeOfDay.Any,
        Guid? preferredDoctorId = null,
        Guid? preferredFacilityId = null)
    {
        if (earliestDate.HasValue && latestDate.HasValue && earliestDate > latestDate)
        {
            throw new ArgumentException("Earliest date cannot be after latest date.", nameof(earliestDate));
        }

        if (!Enum.IsDefined(preferredTimeOfDay))
        {
            throw new ArgumentOutOfRangeException(
                nameof(preferredTimeOfDay),
                preferredTimeOfDay,
                "Preferred time of day is not valid.");
        }

        if (preferredDoctorId == Guid.Empty)
        {
            throw new ArgumentException("Preferred doctor id cannot be empty.", nameof(preferredDoctorId));
        }

        if (preferredFacilityId == Guid.Empty)
        {
            throw new ArgumentException("Preferred facility id cannot be empty.", nameof(preferredFacilityId));
        }

        EarliestDate = earliestDate;
        LatestDate = latestDate;
        PreferredTimeOfDay = preferredTimeOfDay;
        PreferredDoctorId = preferredDoctorId;
        PreferredFacilityId = preferredFacilityId;
    }
}
