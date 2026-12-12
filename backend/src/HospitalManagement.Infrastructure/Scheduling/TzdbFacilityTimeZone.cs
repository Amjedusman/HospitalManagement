using HospitalManagement.Application.Features.Scheduling.Interfaces;
using HospitalManagement.Domain.Appointments.ValueObjects;
using HospitalManagement.Domain.Scheduling.Facilities.ValueObjects;
using HospitalManagement.Domain.Scheduling.Services;
using NodaTime;
using NodaTime.TimeZones;

namespace HospitalManagement.Infrastructure.Scheduling;

internal sealed class TzdbFacilityTimeZone : IFacilityTimeZone
{
    public string? FindCanonicalId(string? timeZoneId) =>
        timeZoneId is not null && TzdbDateTimeZoneSource.Default.CanonicalIdMap.TryGetValue(timeZoneId, out var canonical)
            ? canonical
            : null;

    public bool IsOpen(FacilityOperatingSchedule operatingSchedule, AppointmentSchedule appointment)
    {
        var zone = DateTimeZoneProviders.Tzdb.GetZoneOrNull(operatingSchedule.TimeZoneId);
        if (zone is null)
        {
            return false;
        }

        return LocalSlices(zone, appointment).All(slice => SchedulingConflictPolicy.Covers(
            operatingSchedule.HoursOn(slice.Date).Select(interval =>
                (interval.StartMinute * TimeSpan.TicksPerMinute, interval.EndMinute * TimeSpan.TicksPerMinute)),
            slice.Start, slice.End));
    }

    public IReadOnlyList<DateTimeOffset> FindOpeningBoundaries(
        FacilityOperatingSchedule operatingSchedule, AppointmentSchedule interval)
    {
        var zone = DateTimeZoneProviders.Tzdb.GetZoneOrNull(operatingSchedule.TimeZoneId);
        if (zone is null)
        {
            return [];
        }

        var boundaries = new SortedSet<DateTimeOffset>();
        foreach (var slice in LocalSlices(zone, interval))
        {
            foreach (var hours in operatingSchedule.HoursOn(slice.Date))
            {
                var start = Math.Max(slice.Start, hours.StartMinute * TimeSpan.TicksPerMinute);
                var end = Math.Min(slice.End, hours.EndMinute * TimeSpan.TicksPerMinute);
                if (start < end)
                {
                    var utcTicks = slice.Date.ToDateTime(TimeOnly.MinValue).Ticks + start - slice.Offset.Ticks;
                    boundaries.Add(new DateTimeOffset(utcTicks, TimeSpan.Zero));
                }
            }
        }

        return boundaries.ToArray();
    }

    private static IEnumerable<(DateOnly Date, long Start, long End, TimeSpan Offset)> LocalSlices(
        DateTimeZone zone, AppointmentSchedule appointment)
    {
        var cursor = Instant.FromDateTimeOffset(appointment.Start);
        var end = Instant.FromDateTimeOffset(appointment.End);
        while (cursor < end)
        {
            var zoneInterval = zone.GetZoneInterval(cursor);
            var segmentEnd = zoneInterval.HasEnd && zoneInterval.End < end ? zoneInterval.End : end;
            // The exclusive end of this segment must use the old offset at a transition.
            var offset = zoneInterval.WallOffset.ToTimeSpan();
            var localStart = cursor.ToDateTimeUtc().Add(offset);
            var localEnd = segmentEnd.ToDateTimeUtc().Add(offset);
            while (localStart < localEnd)
            {
                var midnight = localStart.Date;
                var nextMidnight = midnight == DateTime.MaxValue.Date ? DateTime.MaxValue : midnight.AddDays(1);
                var sliceEnd = nextMidnight < localEnd ? nextMidnight : localEnd;
                yield return (DateOnly.FromDateTime(midnight), localStart.Ticks - midnight.Ticks,
                    sliceEnd.Ticks - midnight.Ticks, offset);
                localStart = sliceEnd;
            }

            cursor = segmentEnd;
        }
    }
}
