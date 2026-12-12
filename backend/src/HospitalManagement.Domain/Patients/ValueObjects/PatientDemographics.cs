namespace HospitalManagement.Domain.Patients.ValueObjects;

public sealed record PatientDemographics
{
    public string FirstName { get; }
    public string LastName { get; }
    public DateOnly DateOfBirth { get; }

    public PatientDemographics(string firstName, string lastName, DateOnly dateOfBirth)
    {
        FirstName = ValidateName(firstName, nameof(firstName));
        LastName = ValidateName(lastName, nameof(lastName));

        if (dateOfBirth > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new ArgumentException("Date of birth cannot be in the future.", nameof(dateOfBirth));
        }

        DateOfBirth = dateOfBirth;
    }

    public string FullName => $"{FirstName} {LastName}";

    /// <summary>Age is derived from date of birth and is never stored separately.</summary>
    public int Age
    {
        get
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var age = today.Year - DateOfBirth.Year;
            if (DateOfBirth > today.AddYears(-age))
            {
                age--;
            }

            return age;
        }
    }

    private static string ValidateName(string value, string paramName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Name is required.", paramName);
        }

        var trimmed = value.Trim();
        if (trimmed.Length > 100)
        {
            throw new ArgumentException("Name cannot exceed 100 characters.", paramName);
        }

        return trimmed;
    }
}
