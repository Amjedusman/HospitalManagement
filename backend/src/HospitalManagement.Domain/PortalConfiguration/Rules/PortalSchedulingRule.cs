using HospitalManagement.Domain.PortalConfiguration.Exceptions;
using HospitalManagement.Domain.PortalConfiguration.ValueObjects;

namespace HospitalManagement.Domain.PortalConfiguration.Rules;

public static class PortalSchedulingRule
{
    public static bool IsWithinBookingWindow(
        PortalSchedulingRules rules,
        DateTimeOffset now,
        DateTimeOffset requestedStart)
    {
        var (earliest, latest) = GetBookingWindow(rules, now);
        return requestedStart >= earliest && requestedStart <= latest;
    }

    public static (DateTimeOffset Earliest, DateTimeOffset Latest) GetBookingWindow(
        PortalSchedulingRules rules, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(rules);
        return (now.AddHours(rules.MinLeadTimeHours), now.AddDays(rules.MaxAdvanceBookingDays));
    }

    public static bool IsWithinBookingWindow(
        PortalSchedulingRules rules,
        DateTimeOffset now,
        DateOnly requestedDate)
    {
        ArgumentNullException.ThrowIfNull(rules);

        var utcNow = now.UtcDateTime;
        // Both endpoint dates overlap the inclusive booking interval.
        var firstDay = DateOnly.FromDateTime(utcNow.AddHours(rules.MinLeadTimeHours));
        var lastDay = DateOnly.FromDateTime(utcNow.AddDays(rules.MaxAdvanceBookingDays));
        return requestedDate >= firstDay && requestedDate <= lastDay;
    }

    public static void EnsureWithinBookingWindow(
        PortalSchedulingRules rules,
        DateTimeOffset now,
        DateTimeOffset requestedStart)
    {
        if (!IsWithinBookingWindow(rules, now, requestedStart))
        {
            throw new PortalConfigurationDomainException(
                "The requested appointment time is outside the portal booking window.");
        }
    }

    public static bool IsWithinCancellationWindow(
        PortalSchedulingRules rules,
        DateTimeOffset now,
        DateTimeOffset appointmentStart)
    {
        if (rules is null)
        {
            throw new ArgumentNullException(nameof(rules));
        }

        return appointmentStart - now <= TimeSpan.FromHours(rules.CancellationWindowHours);
    }

    public static void EnsureWithinCancellationWindow(
        PortalSchedulingRules rules,
        DateTimeOffset now,
        DateTimeOffset appointmentStart)
    {
        if (!IsWithinCancellationWindow(rules, now, appointmentStart))
        {
            throw new PortalConfigurationDomainException(
                "The appointment is outside the allowed cancellation window.");
        }
    }
}
