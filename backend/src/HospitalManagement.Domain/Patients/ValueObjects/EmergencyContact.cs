namespace HospitalManagement.Domain.Patients.ValueObjects;

public sealed record EmergencyContact
{
    public string Name { get; }
    public string Relationship { get; }
    public PhoneNumber PhoneNumber { get; }

    public EmergencyContact(string name, string relationship, PhoneNumber phoneNumber)
    {
        Name = Require(name, nameof(name), 100);
        Relationship = Require(relationship, nameof(relationship), 50);
        PhoneNumber = phoneNumber ?? throw new ArgumentNullException(nameof(phoneNumber));
    }

    private static string Require(string value, string paramName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Emergency contact value is required.", paramName);
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"Emergency contact value cannot exceed {maxLength} characters.", paramName);
        }

        return trimmed;
    }
}
