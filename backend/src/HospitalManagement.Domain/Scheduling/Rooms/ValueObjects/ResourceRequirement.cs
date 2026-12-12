namespace HospitalManagement.Domain.Scheduling.Rooms.ValueObjects;

public sealed record ResourceRequirement
{
    public string Name { get; }
    public int Quantity { get; }
    public bool IsMandatory { get; }

    public ResourceRequirement(string name, int quantity, bool isMandatory = true)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Resource name is required.", nameof(name));
        }

        var trimmed = name.Trim();
        if (trimmed.Length > 100)
        {
            throw new ArgumentException("Resource name cannot exceed 100 characters.", nameof(name));
        }

        if (quantity <= 0)
        {
            throw new ArgumentException("Resource quantity must be greater than zero.", nameof(quantity));
        }

        Name = trimmed;
        Quantity = quantity;
        IsMandatory = isMandatory;
    }
}
