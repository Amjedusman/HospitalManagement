using HospitalManagement.Domain.Scheduling.Facilities.Exceptions;
using HospitalManagement.Domain.Scheduling.Facilities.ValueObjects;

namespace HospitalManagement.Domain.Scheduling.Facilities.Aggregates;

public sealed class Facility
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = null!;
    public FacilityAddress Address { get; private set; } = null!;
    public FacilityContact Contact { get; private set; } = null!;
    public string? TimeZoneId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private Facility()
    {
    }

    public Facility(string name, FacilityAddress address, FacilityContact contact)
    {
        Name = ValidateName(name);
        Address = address ?? throw new ArgumentNullException(nameof(address));
        Contact = contact ?? throw new ArgumentNullException(nameof(contact));

        Id = Guid.NewGuid();
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void UpdateDetails(string name)
    {
        Name = ValidateName(name);
        Touch();
    }

    public void UpdateAddress(FacilityAddress address)
    {
        Address = address ?? throw new ArgumentNullException(nameof(address));
        Touch();
    }

    public void UpdateContact(FacilityContact contact)
    {
        Contact = contact ?? throw new ArgumentNullException(nameof(contact));
        Touch();
    }

    public void ConfigureOperatingSchedule(FacilityOperatingSchedule schedule)
    {
        ArgumentNullException.ThrowIfNull(schedule);
        if (TimeZoneId is not null)
        {
            throw new FacilityDomainException("This facility already has an operating schedule.");
        }

        TimeZoneId = schedule.TimeZoneId;
        Touch();
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new FacilityDomainException("Facility name is required.");
        }

        var trimmed = name.Trim();
        if (trimmed.Length > 150)
        {
            throw new FacilityDomainException("Facility name cannot exceed 150 characters.");
        }

        return trimmed;
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
