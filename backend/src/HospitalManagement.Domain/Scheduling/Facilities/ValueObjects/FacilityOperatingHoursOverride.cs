using HospitalManagement.Domain.Scheduling.Facilities.Exceptions;

namespace HospitalManagement.Domain.Scheduling.Facilities.ValueObjects;

public sealed record FacilityOperatingHoursOverride
{
    public FacilityOperatingHoursOverride(DateOnly date, IEnumerable<LocalOperatingInterval> intervals)
    {
        if (date == default)
        {
            throw new FacilityDomainException("An operating hours override requires a date.");
        }

        Date = date;
        Intervals = LocalOperatingInterval.OrderAndValidate(intervals);
    }

    public DateOnly Date { get; }
    public IReadOnlyList<LocalOperatingInterval> Intervals { get; }
}
