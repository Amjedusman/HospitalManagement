namespace HospitalManagement.Domain.HealthcareProfessionals.Doctors.ValueObjects;

public sealed record Specialty
{
    public string Name { get; }
    public string? Description { get; }

    public Specialty(string name, string? description = null)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Specialty name is required.", nameof(name));
        }

        var trimmed = name.Trim();
        if (trimmed.Length > 100)
        {
            throw new ArgumentException("Specialty name cannot exceed 100 characters.", nameof(name));
        }

        Name = trimmed;
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }
}
