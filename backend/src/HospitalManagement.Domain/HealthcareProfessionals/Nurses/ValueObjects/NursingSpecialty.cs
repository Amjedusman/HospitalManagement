namespace HospitalManagement.Domain.HealthcareProfessionals.Nurses.ValueObjects;

public sealed record NursingSpecialty
{
    public string Name { get; }
    public string? Description { get; }

    public NursingSpecialty(string name, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Nursing specialty name is required.", nameof(name));
        }

        var trimmed = name.Trim();
        if (trimmed.Length > 100)
        {
            throw new ArgumentException("Nursing specialty name cannot exceed 100 characters.", nameof(name));
        }

        Name = trimmed;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }
}
