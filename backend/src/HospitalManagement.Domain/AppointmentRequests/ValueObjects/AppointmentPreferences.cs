using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;

namespace HospitalManagement.Domain.AppointmentRequests.ValueObjects;

public sealed record AppointmentPreferences
{
    public DateOnly? EarliestDate { get; }
    public DateOnly? LatestDate { get; }
    public PreferredTimeOfDay PreferredTimeOfDay { get; }
    public Guid? PreferredDoctorId { get; }
    public Guid? PreferredFacilityId { get; }
    public string? Department { get; }

    public AppointmentPreferences(
        DateOnly? earliestDate = null,
        DateOnly? latestDate = null,
        PreferredTimeOfDay preferredTimeOfDay = PreferredTimeOfDay.Any,
        Guid? preferredDoctorId = null,
        Guid? preferredFacilityId = null,
        string? department = null)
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
        Department = string.IsNullOrWhiteSpace(department) ? null : department.Trim();
        if (Department?.Length > Doctor.DepartmentMaxLength)
        {
            throw new ArgumentException("Department cannot exceed 100 characters.", nameof(department));
        }
    }
}
