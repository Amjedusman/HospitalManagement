namespace HospitalManagement.Domain.PortalConfiguration.ValueObjects;

public sealed record PortalSchedulingRules
{
    public int MinLeadTimeHours { get; }
    public int MaxAdvanceBookingDays { get; }
    public int CancellationWindowHours { get; }

    public PortalSchedulingRules(
        int minLeadTimeHours,
        int maxAdvanceBookingDays,
        int cancellationWindowHours)
    {
        if (minLeadTimeHours < 0)
        {
            throw new ArgumentException("Minimum lead time cannot be negative.", nameof(minLeadTimeHours));
        }

        if (maxAdvanceBookingDays is < 1 or > 365)
        {
            throw new ArgumentException("Maximum advance booking days must be between 1 and 365.", nameof(maxAdvanceBookingDays));
        }

        if (cancellationWindowHours < 0)
        {
            throw new ArgumentException("Cancellation window cannot be negative.", nameof(cancellationWindowHours));
        }

        if (minLeadTimeHours > maxAdvanceBookingDays * 24)
        {
            throw new ArgumentException(
                "Minimum lead time cannot exceed the maximum advance booking window.",
                nameof(minLeadTimeHours));
        }

        MinLeadTimeHours = minLeadTimeHours;
        MaxAdvanceBookingDays = maxAdvanceBookingDays;
        CancellationWindowHours = cancellationWindowHours;
    }
}
