using HospitalManagement.Domain.AppointmentRequests.Enums;

namespace HospitalManagement.Domain.AppointmentRequests.ValueObjects;

public sealed record ClinicalOptionSnapshot(Guid Id, string CanonicalName, string Name);

public sealed record ClinicalSelection
{
    public IReadOnlyList<ClinicalOptionSnapshot> Options { get; }
    public string? OtherText { get; }

    public ClinicalSelection(IReadOnlyList<ClinicalOptionSnapshot> options, string? otherText)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.Any(option => option is null || option.Id == Guid.Empty ||
                string.IsNullOrWhiteSpace(option.Name) || string.IsNullOrWhiteSpace(option.CanonicalName)) ||
            options.Select(option => option.Id).Distinct().Count() != options.Count)
        {
            throw new ArgumentException("Select valid, distinct catalogue options.", nameof(options));
        }

        Options = Array.AsReadOnly(options.ToArray());
        OtherText = string.IsNullOrWhiteSpace(otherText) ? null : otherText.Trim();
    }

    internal bool HasValue => Options.Count > 0 || OtherText is not null;

    internal void CheckTextLength(int maxLength)
    {
        if (OtherText?.Length > maxLength)
        {
            throw new ArgumentException($"Other text cannot exceed {maxLength} characters.");
        }
    }
}

public sealed record AllergyReport
{
    public AllergyReportStatus? Status { get; }
    public ClinicalSelection Selection { get; }

    public AllergyReport(AllergyReportStatus? status, ClinicalSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        if (status is { } value && !Enum.IsDefined(value))
        {
            throw new ArgumentOutOfRangeException(nameof(status));
        }

        if ((status == AllergyReportStatus.Reported) != selection.HasValue)
        {
            throw new ArgumentException("Only reported allergies may contain allergy information, and reported allergies require it.", nameof(selection));
        }

        selection.CheckTextLength(1000);
        Status = status;
        Selection = selection;
    }
}

public sealed record VisitSelections
{
    public ClinicalSelection Reason { get; }
    public ClinicalSelection Symptoms { get; }

    public VisitSelections(ClinicalSelection reason, ClinicalSelection symptoms)
    {
        ArgumentNullException.ThrowIfNull(reason);
        ArgumentNullException.ThrowIfNull(symptoms);
        if (reason.Options.Count + (reason.OtherText is null ? 0 : 1) != 1)
        {
            throw new ArgumentException("Provide exactly one reason or an Other description.", nameof(reason));
        }

        if (!symptoms.HasValue)
        {
            throw new ArgumentException("Provide at least one symptom or an Other description.", nameof(symptoms));
        }

        reason.CheckTextLength(500);
        symptoms.CheckTextLength(2000);
        Reason = reason;
        Symptoms = symptoms;
    }
}

public sealed record ClinicalContextSelections
{
    public ClinicalSelection MedicalHistory { get; }
    public ClinicalSelection CurrentMedications { get; }
    public AllergyReport Allergies { get; }

    public ClinicalContextSelections(ClinicalSelection medicalHistory, ClinicalSelection currentMedications, AllergyReport allergies)
    {
        ArgumentNullException.ThrowIfNull(medicalHistory);
        ArgumentNullException.ThrowIfNull(currentMedications);
        ArgumentNullException.ThrowIfNull(allergies);
        medicalHistory.CheckTextLength(2000);
        currentMedications.CheckTextLength(2000);
        MedicalHistory = medicalHistory;
        CurrentMedications = currentMedications;
        Allergies = allergies;
    }
}
