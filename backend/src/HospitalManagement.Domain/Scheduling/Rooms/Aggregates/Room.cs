using HospitalManagement.Domain.Scheduling.Rooms.Enums;
using HospitalManagement.Domain.Scheduling.Rooms.Exceptions;
using HospitalManagement.Domain.Scheduling.Rooms.ValueObjects;

namespace HospitalManagement.Domain.Scheduling.Rooms.Aggregates;

public sealed class Room
{
    public Guid Id { get; private set; }
    public Guid FacilityId { get; private set; }
    public string Name { get; private set; } = null!;
    public RoomType RoomType { get; private set; }
    public int Capacity { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private readonly List<ResourceRequirement> _resourceRequirements = new();

    public IReadOnlyCollection<ResourceRequirement> ResourceRequirements => _resourceRequirements.AsReadOnly();

    private Room()
    {
    }

    public Room(Guid facilityId, string name, RoomType roomType, int capacity)
    {
        if (facilityId == Guid.Empty)
        {
            throw new RoomDomainException("Facility id is required.");
        }

        if (!Enum.IsDefined(roomType))
        {
            throw new RoomDomainException("Room type is not valid.");
        }

        if (capacity <= 0)
        {
            throw new RoomDomainException("Room capacity must be greater than zero.");
        }

        FacilityId = facilityId;
        Name = ValidateName(name);
        RoomType = roomType;
        Capacity = capacity;
        IsActive = true;
        Id = Guid.NewGuid();
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void UpdateDetails(string name, RoomType roomType, int capacity)
    {
        if (!Enum.IsDefined(roomType))
        {
            throw new RoomDomainException("Room type is not valid.");
        }

        if (capacity <= 0)
        {
            throw new RoomDomainException("Room capacity must be greater than zero.");
        }

        Name = ValidateName(name);
        RoomType = roomType;
        Capacity = capacity;
        Touch();
    }

    public void AddResourceRequirement(ResourceRequirement requirement)
    {
        if (requirement is null)
        {
            throw new ArgumentNullException(nameof(requirement));
        }

        if (_resourceRequirements.Any(
                r => string.Equals(r.Name, requirement.Name, StringComparison.OrdinalIgnoreCase)))
        {
            throw new RoomDomainException($"Resource requirement '{requirement.Name}' is already recorded.");
        }

        _resourceRequirements.Add(requirement);
        Touch();
    }

    public void RemoveResourceRequirement(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Resource name is required.", nameof(name));
        }

        var existing = _resourceRequirements.FirstOrDefault(
            r => string.Equals(r.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));

        if (existing is null)
        {
            throw new RoomDomainException($"Resource requirement '{name}' is not recorded.");
        }

        _resourceRequirements.Remove(existing);
        Touch();
    }

    public void Activate()
    {
        if (IsActive)
        {
            throw new RoomDomainException("Room is already active.");
        }

        IsActive = true;
        Touch();
    }

    public void Deactivate()
    {
        if (!IsActive)
        {
            throw new RoomDomainException("Room is already inactive.");
        }

        IsActive = false;
        Touch();
    }

    public void EnsureActive()
    {
        if (!IsActive)
        {
            throw new RoomDomainException("Room is inactive.");
        }
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new RoomDomainException("Room name is required.");
        }

        var trimmed = name.Trim();
        if (trimmed.Length > 100)
        {
            throw new RoomDomainException("Room name cannot exceed 100 characters.");
        }

        return trimmed;
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
