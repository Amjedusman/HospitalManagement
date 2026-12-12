using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.Appointments.Aggregates;
using HospitalManagement.Domain.Appointments.Exceptions;
using HospitalManagement.Domain.Appointments.ValueObjects;
using HospitalManagement.Domain.Scheduling.Facilities.Exceptions;
using HospitalManagement.Domain.Scheduling.Facilities.ValueObjects;
using HospitalManagement.Domain.Scheduling.Services;

namespace HospitalManagement.Domain.Tests;

public sealed class SchedulingTests
{
    [Fact]
    public void CoverageAllowsAdjacentPeriodsAndRejectsGaps()
    {
        var start = new DateTimeOffset(2026, 12, 15, 9, 0, 0, TimeSpan.Zero);
        var middle = start.AddMinutes(30);
        var end = start.AddHours(1);

        Assert.True(SchedulingConflictPolicy.Covers([(middle, end), (start, middle)], start, end));
        Assert.False(SchedulingConflictPolicy.Covers([(start, middle), (middle.AddMinutes(1), end)], start, end));
        Assert.False(SchedulingConflictPolicy.Overlaps(start, middle, middle, end));
        Assert.Throws<ArgumentException>(() => new AppointmentSchedule(start, start));
    }

    [Fact]
    public void OperatingHoursRejectOverlapAndExplicitClosureOverridesWeeklyHours()
    {
        var day = new DateOnly(2026, 12, 15);
        var interval = new LocalOperatingInterval(480, 1080);
        var weekly = new[] { (day.DayOfWeek, interval) };

        Assert.Throws<FacilityDomainException>(() => new FacilityOperatingSchedule("Etc/UTC",
            [.. weekly, (day.DayOfWeek, new LocalOperatingInterval(540, 600))], [], []));
        Assert.Throws<FacilityDomainException>(() => new LocalOperatingInterval(1440, 1440));

        var policy = new FacilityOperatingSchedule("Etc/UTC", weekly, [VisitType.Consultation], [new(day, [])]);
        Assert.Empty(policy.HoursOn(day));
        Assert.Equal(interval, Assert.Single(policy.HoursOn(day.AddDays(7))));
    }

    [Fact]
    public void AppointmentStoresOptionalNurseWithoutChangingLegacyConstruction()
    {
        var patient = Guid.NewGuid();
        var doctor = Guid.NewGuid();
        var facility = Guid.NewGuid();
        var nurse = Guid.NewGuid();
        var start = DateTimeOffset.UtcNow;
        var schedule = new AppointmentSchedule(start, start.AddHours(1));

        Assert.Null(new Appointment(patient, doctor, facility, null, schedule, "Test").NurseId);
        Assert.Equal(nurse, new Appointment(patient, doctor, facility, null, schedule, "Test", nurseId: nurse).NurseId);
        Assert.Throws<AppointmentDomainException>(() =>
            new Appointment(patient, doctor, facility, null, schedule, "Test", nurseId: Guid.Empty));
    }
}
