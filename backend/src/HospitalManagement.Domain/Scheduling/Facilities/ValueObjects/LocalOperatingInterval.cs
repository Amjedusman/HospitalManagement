using HospitalManagement.Domain.Scheduling.Facilities.Exceptions;

namespace HospitalManagement.Domain.Scheduling.Facilities.ValueObjects;

public sealed record LocalOperatingInterval
{
    public const int MinutesPerDay = 1440;

    public LocalOperatingInterval(int startMinute, int endMinute)
    {
        if (startMinute < 0 || endMinute > MinutesPerDay || startMinute >= endMinute)
        {
            throw new FacilityDomainException("Operating hours must be a positive interval within one local day.");
        }

        StartMinute = startMinute;
        EndMinute = endMinute;
    }

    public int StartMinute { get; }
    public int EndMinute { get; }

    internal static IReadOnlyList<LocalOperatingInterval> OrderAndValidate(IEnumerable<LocalOperatingInterval> intervals)
    {
        var ordered = intervals.OrderBy(interval => interval.StartMinute).ToList();
        for (var index = 1; index < ordered.Count; index++)
        {
            if (ordered[index].StartMinute < ordered[index - 1].EndMinute)
            {
                throw new FacilityDomainException("Operating hours cannot overlap within the same day.");
            }
        }

        return ordered.AsReadOnly();
    }
}
