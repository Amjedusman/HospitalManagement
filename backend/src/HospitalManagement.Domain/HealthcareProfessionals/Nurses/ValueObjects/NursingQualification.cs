namespace HospitalManagement.Domain.HealthcareProfessionals.Nurses.ValueObjects;

public sealed record NursingQualification
{
    public string Title { get; }
    public string Institution { get; }
    public int YearObtained { get; }

    public NursingQualification(string title, string institution, int yearObtained)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ArgumentException("Qualification title is required.", nameof(title));
        }

        if (string.IsNullOrWhiteSpace(institution))
        {
            throw new ArgumentException("Qualification institution is required.", nameof(institution));
        }

        var trimmedTitle = title.Trim();
        var trimmedInstitution = institution.Trim();
        if (trimmedTitle.Length > 150)
        {
            throw new ArgumentException("Qualification title cannot exceed 150 characters.", nameof(title));
        }

        if (trimmedInstitution.Length > 150)
        {
            throw new ArgumentException("Qualification institution cannot exceed 150 characters.", nameof(institution));
        }

        var maxYear = DateTime.UtcNow.Year + 1;
        if (yearObtained < 1900 || yearObtained > maxYear)
        {
            throw new ArgumentException("Qualification year is not valid.", nameof(yearObtained));
        }

        Title = trimmedTitle;
        Institution = trimmedInstitution;
        YearObtained = yearObtained;
    }
}
