using HospitalManagement.Domain.AppointmentRequests.Enums;

namespace HospitalManagement.Domain.AppointmentRequests.ValueObjects;

public sealed record VisitDetails
{
    public VisitSelections Selections { get; }
    public int? DurationInDays { get; }
    public DateOnly? SymptomOnset { get; }
    public VisitType? VisitType { get; }

    public VisitDetails(
        VisitSelections selections,
        int? durationInDays = null,
        DateOnly? symptomOnset = null,
        VisitType? visitType = null)
    {
        ArgumentNullException.ThrowIfNull(selections);

        if (durationInDays is < 0)
        {
            throw new ArgumentException("Symptom duration cannot be negative.", nameof(durationInDays));
        }

        if (symptomOnset > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new ArgumentException("Symptom onset cannot be in the future.", nameof(symptomOnset));
        }

        if (visitType is { } type && !Enum.IsDefined(type))
        {
            throw new ArgumentOutOfRangeException(nameof(visitType), "Visit type is not valid.");
        }

        Selections = selections;
        DurationInDays = durationInDays;
        SymptomOnset = symptomOnset;
        VisitType = visitType;
    }
}
