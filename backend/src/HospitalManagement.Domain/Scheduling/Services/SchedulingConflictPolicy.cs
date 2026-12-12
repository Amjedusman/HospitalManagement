using HospitalManagement.Domain.Scheduling.Availability.Exceptions;
using AvailabilityAggregate = HospitalManagement.Domain.Scheduling.Availability.Aggregates.Availability;

namespace HospitalManagement.Domain.Scheduling.Services;

/// <summary>
/// Cross-aggregate scheduling policy. Conflict detection is coordinated here
/// rather than by mutating another aggregate's state.
/// </summary>
public static class SchedulingConflictPolicy
{
    public static bool Covers<T>(IEnumerable<(T Start, T End)> periods, T start, T end)
        where T : IComparable<T>
    {
        if (start.CompareTo(end) >= 0)
        {
            throw new ArgumentException("Coverage requires a positive interval.", nameof(end));
        }

        var coveredThrough = start;
        foreach (var period in periods.OrderBy(period => period.Start))
        {
            if (period.Start.CompareTo(coveredThrough) > 0)
            {
                return false;
            }

            if (period.End.CompareTo(coveredThrough) > 0)
            {
                coveredThrough = period.End;
            }

            if (coveredThrough.CompareTo(end) >= 0)
            {
                return true;
            }
        }

        return false;
    }

    public static bool Overlaps(
        DateTimeOffset start1,
        DateTimeOffset end1,
        DateTimeOffset start2,
        DateTimeOffset end2)
    {
        if (end1 <= start1)
        {
            throw new ArgumentException("The first period end must be after its start.", nameof(end1));
        }

        if (end2 <= start2)
        {
            throw new ArgumentException("The second period end must be after its start.", nameof(end2));
        }

        return start1 < end2 && start2 < end1;
    }

    public static bool HasConflict(
        IEnumerable<AvailabilityAggregate> existingAvailability,
        DateTimeOffset start,
        DateTimeOffset end,
        Guid? excludeAvailabilityId = null)
    {
        if (existingAvailability is null)
        {
            throw new ArgumentNullException(nameof(existingAvailability));
        }

        if (end <= start)
        {
            throw new ArgumentException("Requested period end must be after its start.", nameof(end));
        }

        return existingAvailability.Any(a =>
            a.Id != excludeAvailabilityId &&
            Overlaps(a.Start, a.End, start, end));
    }

    public static void EnsureNoConflict(
        IEnumerable<AvailabilityAggregate> existingAvailability,
        DateTimeOffset start,
        DateTimeOffset end,
        Guid? excludeAvailabilityId = null)
    {
        if (HasConflict(existingAvailability, start, end, excludeAvailabilityId))
        {
            throw new AvailabilityDomainException(
                "The requested period conflicts with existing availability.");
        }
    }
}
