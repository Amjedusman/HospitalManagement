using HospitalManagement.Domain.Scheduling.Availability.Enums;
using HospitalManagement.Domain.Scheduling.Availability.Exceptions;

namespace HospitalManagement.Domain.Scheduling.Availability.Aggregates;

public sealed class Availability
{
    public Guid Id { get; private set; }
    public AvailabilityResourceType ResourceType { get; private set; }
    public Guid ResourceId { get; private set; }
    public Guid? FacilityId { get; private set; }
    public DateOnly Date { get; private set; }
    public bool IsSeeded { get; private set; }
    public DateTimeOffset Start { get; private set; }
    public DateTimeOffset End { get; private set; }
    public AvailabilityStatus Status { get; private set; }
    public Guid? BookedAppointmentId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private Availability()
    {
    }

    public Availability(
        AvailabilityResourceType resourceType,
        Guid resourceId,
        DateTimeOffset start,
        DateTimeOffset end,
        Guid? facilityId = null)
    {
        if (!Enum.IsDefined(resourceType))
        {
            throw new AvailabilityDomainException("Availability resource type is not valid.");
        }

        if (resourceId == Guid.Empty)
        {
            throw new AvailabilityDomainException("Availability resource id is required.");
        }

        if (facilityId == Guid.Empty)
        {
            throw new AvailabilityDomainException("The facility identifier must be valid.");
        }

        ValidatePeriod(start, end);

        Id = Guid.NewGuid();
        ResourceType = resourceType;
        ResourceId = resourceId;
        FacilityId = facilityId;
        Start = start.ToUniversalTime();
        End = end.ToUniversalTime();
        Date = DateOnly.FromDateTime(Start.UtcDateTime);
        Status = AvailabilityStatus.Available;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public static Availability CreateSeeded(AvailabilityResourceType type, Guid resourceId, Guid facilityId,
        DateTimeOffset start)
    {
        if (facilityId == Guid.Empty)
            throw new AvailabilityDomainException("A seeded interval requires a facility.");

        return new Availability(type, resourceId, start, start.AddMinutes(30), facilityId) { IsSeeded = true };
    }

    public void Book(Guid appointmentId)
    {
        if (appointmentId == Guid.Empty)
        {
            throw new AvailabilityDomainException("Appointment id is required.");
        }

        if (Status != AvailabilityStatus.Available)
        {
            throw new AvailabilityDomainException("Only available time can be booked.");
        }

        Status = AvailabilityStatus.Booked;
        BookedAppointmentId = appointmentId;
        Touch();
    }

    public void Release()
    {
        if (Status != AvailabilityStatus.Booked)
        {
            throw new AvailabilityDomainException("Only booked time can be released.");
        }

        Status = AvailabilityStatus.Available;
        BookedAppointmentId = null;
        Touch();
    }

    public void Block()
    {
        if (Status != AvailabilityStatus.Available)
        {
            throw new AvailabilityDomainException("Only available time can be blocked.");
        }

        Status = AvailabilityStatus.Blocked;
        Touch();
    }

    public void Unblock()
    {
        if (Status != AvailabilityStatus.Blocked)
        {
            throw new AvailabilityDomainException("Only blocked time can be unblocked.");
        }

        Status = AvailabilityStatus.Available;
        Touch();
    }

    public void Reschedule(DateTimeOffset start, DateTimeOffset end)
    {
        if (Status == AvailabilityStatus.Booked)
        {
            throw new AvailabilityDomainException("Booked time cannot be rescheduled. Release it first.");
        }

        ValidatePeriod(start, end);
        Start = start.ToUniversalTime();
        End = end.ToUniversalTime();
        Date = DateOnly.FromDateTime(Start.UtcDateTime);
        Touch();
    }

    private static void ValidatePeriod(DateTimeOffset start, DateTimeOffset end)
    {
        if (start == default)
        {
            throw new AvailabilityDomainException("Availability start is required.");
        }

        if (end <= start)
        {
            throw new AvailabilityDomainException("Availability end must be after start.");
        }
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
