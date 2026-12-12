using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.Scheduling.Facilities.Exceptions;

namespace HospitalManagement.Domain.Scheduling.Facilities.ValueObjects;

public sealed class FacilityOperatingSchedule
{
    private readonly Dictionary<DayOfWeek, IReadOnlyList<LocalOperatingInterval>> _weekly;
    private readonly Dictionary<DateOnly, FacilityOperatingHoursOverride> _overrides;

    public FacilityOperatingSchedule(
        string timeZoneId,
        IEnumerable<(DayOfWeek Day, LocalOperatingInterval Interval)> weekly,
        IEnumerable<VisitType> supportedVisitTypes,
        IEnumerable<FacilityOperatingHoursOverride> overrides)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId) || timeZoneId.Length > 128)
        {
            throw new FacilityDomainException("A facility time zone is required.");
        }

        TimeZoneId = timeZoneId;
        _weekly = weekly.GroupBy(entry => entry.Day).ToDictionary(
            group => group.Key, group => LocalOperatingInterval.OrderAndValidate(group.Select(entry => entry.Interval)));
        if (_weekly.Keys.Any(day => !Enum.IsDefined(day)))
        {
            throw new FacilityDomainException("Weekly operating hours require a valid weekday.");
        }

        var supported = supportedVisitTypes.ToList();
        if (supported.Any(type => !Enum.IsDefined(type)) || supported.Distinct().Count() != supported.Count)
        {
            throw new FacilityDomainException("Facility visit types must be valid and unique.");
        }

        SupportedVisitTypes = supported.Order().ToList().AsReadOnly();
        _overrides = new();
        foreach (var dateOverride in overrides)
        {
            if (!_overrides.TryAdd(dateOverride.Date, dateOverride))
            {
                throw new FacilityDomainException("Only one operating hours override is allowed per date.");
            }
        }
    }

    public string TimeZoneId { get; }
    public IReadOnlyList<VisitType> SupportedVisitTypes { get; }
    public IEnumerable<(DayOfWeek Day, LocalOperatingInterval Interval)> WeeklyHours =>
        _weekly.OrderBy(day => day.Key).SelectMany(day => day.Value.Select(interval => (day.Key, interval)));

    public IReadOnlyList<LocalOperatingInterval> HoursOn(DateOnly date)
    {
        if (_overrides.TryGetValue(date, out var dateOverride))
        {
            return dateOverride.Intervals;
        }

        return _weekly.TryGetValue(date.DayOfWeek, out var weeklyHours) ? weeklyHours : [];
    }

    public bool HasSameWeeklyPolicy(FacilityOperatingSchedule other) =>
        TimeZoneId == other.TimeZoneId &&
        SupportedVisitTypes.SequenceEqual(other.SupportedVisitTypes) &&
        WeeklyHours.SequenceEqual(other.WeeklyHours);
}
