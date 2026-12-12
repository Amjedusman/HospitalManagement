using HospitalManagement.Domain.Appointments.ValueObjects;
using HospitalManagement.Domain.Scheduling.Facilities.ValueObjects;
using HospitalManagement.Infrastructure.Scheduling;

namespace HospitalManagement.Scheduling.Tests;

public sealed class FacilityTimeZoneTests
{
    private readonly TzdbFacilityTimeZone _zone = new();

    [Theory]
    [InlineData("2026-03-08T06:30:00Z", "2026-03-08T07:30:00Z", 60, 240, true)]
    [InlineData("2026-11-01T05:30:00Z", "2026-11-01T06:30:00Z", 60, 120, true)]
    [InlineData("2026-11-01T05:30:00Z", "2026-11-01T06:30:00Z", 75, 105, false)]
    [InlineData("2026-11-01T05:30:00Z", "2026-11-01T06:00:00Z", 90, 120, true)]
    public void EvaluatesAllWallTimesAcrossTransitions(string start, string end, int open, int close, bool expected)
    {
        var schedule = new FacilityOperatingSchedule("America/New_York", [(DayOfWeek.Sunday, new(open, close))], [], []);
        Assert.Equal(expected, _zone.IsOpen(schedule, new(DateTimeOffset.Parse(start), DateTimeOffset.Parse(end))));
    }

    [Fact]
    public void LocalMidnightAndDatedClosuresApplyInFacilityZone()
    {
        var hours = new (DayOfWeek, LocalOperatingInterval)[]
        {
            (DayOfWeek.Friday, new(1320, 1440)),
            (DayOfWeek.Saturday, new(0, 120))
        };
        var appointment = new AppointmentSchedule(
            new(2026, 12, 11, 18, 0, 0, TimeSpan.Zero), new(2026, 12, 11, 20, 30, 0, TimeSpan.Zero));

        Assert.True(_zone.IsOpen(new("Asia/Kolkata", hours, [], []), appointment));
        Assert.False(_zone.IsOpen(new("Asia/Kolkata", hours, [], [new(new(2026, 12, 12), [])]), appointment));
        Assert.False(_zone.IsOpen(new("Etc/UTC", hours, [], []), appointment));
        Assert.Null(_zone.FindCanonicalId("invalid-facility-zone"));
    }

    [Fact]
    public void RepeatedLocalOpeningHasTwoUtcBoundariesAndClosureHasNone()
    {
        var date = new DateOnly(2026, 11, 1);
        var interval = new AppointmentSchedule(
            new(2026, 11, 1, 4, 0, 0, TimeSpan.Zero), new(2026, 11, 1, 8, 0, 0, TimeSpan.Zero));
        var hours = new (DayOfWeek, LocalOperatingInterval)[] { (DayOfWeek.Sunday, new(90, 105)) };
        var schedule = new FacilityOperatingSchedule("America/New_York", hours, [], []);
        var closed = new FacilityOperatingSchedule("America/New_York", hours, [], [new(date, [])]);

        Assert.Equal(new[]
        {
            new DateTimeOffset(2026, 11, 1, 5, 30, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 11, 1, 6, 30, 0, TimeSpan.Zero)
        }, _zone.FindOpeningBoundaries(schedule, interval));
        Assert.Empty(_zone.FindOpeningBoundaries(closed, interval));
    }
}
