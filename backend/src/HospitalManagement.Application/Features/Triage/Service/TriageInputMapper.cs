using System.Text.Json;
using HospitalManagement.Domain.AppointmentRequests.Aggregates;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Domain.Triage.ValueObjects;

namespace HospitalManagement.Application.Features.Triage.Services;

internal sealed class TriageInputMapper(TriageOptions options)
{
    internal const string InputVersion = "direct-selection-v2";

    internal bool HasRequiredConfiguration =>
        !string.IsNullOrWhiteSpace(options.EmergencyPolicyVersion) &&
        !string.IsNullOrWhiteSpace(options.EmergencyGuidance) &&
        !string.IsNullOrWhiteSpace(options.ModelId) && !string.IsNullOrWhiteSpace(options.ModelVersion) &&
        options.EmergencyRules.Length > 0 && options.EmergencyRules.All(rule =>
            rule.CatalogueId != Guid.Empty && IsCode(rule.RuleId));

    internal (TriageInputSnapshot? Input, string? BlockReason) Map(AppointmentRequest request, int age)
    {
        var visit = request.VisitDetails;
        var clinical = request.ClinicalContext.Selections;
        var allergies = clinical.Allergies;
        if (!options.SyntheticFixture && visit.Selections.Symptoms.OtherText is not null)
            return (null, "free_text_symptoms_require_review");

        if (!options.SyntheticFixture && (visit.Selections.Reason.OtherText is not null ||
            clinical.MedicalHistory.OtherText is not null || clinical.CurrentMedications.OtherText is not null ||
            allergies.Selection.OtherText is not null))
            return (null, "unmapped_clinical_input");

        if (age is < 0 or > 120 || visit.DurationInDays is not (>= 0 and <= 36500) ||
            visit.VisitType is not { } visitType || !Enum.IsDefined(visitType) ||
            (allergies.Status is { } allergyStatus && !Enum.IsDefined(allergyStatus)))
            return (null, "missing_or_invalid_required_input");

        var reason = Values(visit.Selections.Reason);
        var symptoms = Values(visit.Selections.Symptoms);
        var history = Values(clinical.MedicalHistory);
        var medications = Values(clinical.CurrentMedications);
        var allergyCodes = Values(allergies.Selection);

        if (reason.Length != 1 || symptoms.Length > 50 || history.Length > 50 ||
            medications.Length > 100 || allergyCodes.Length > 50)
            return (null, "unsupported_model_input");

        var allergyStatusCode = allergies.Status is { } status
            ? JsonNamingPolicy.SnakeCaseLower.ConvertName(status.ToString())
            : "not_provided";

        return (new(age, reason, symptoms, visit.DurationInDays.Value, history, medications, [allergyStatusCode],
            allergyCodes, JsonNamingPolicy.SnakeCaseLower.ConvertName(visitType.ToString())), null);
    }

    private static string[] Values(ClinicalSelection selection)
    {
        var canonical = selection.Options.Select(item => item.CanonicalName);
        return selection.OtherText is { } other ? [.. canonical, other] : [.. canonical];
    }

    internal static bool SameMappedInput(TriageInputSnapshot saved, TriageInputSnapshot current) =>
        saved.Age == current.Age &&
        saved.SymptomDurationDays == current.SymptomDurationDays &&
        saved.VisitType == current.VisitType &&
        saved.ReasonForVisitCode?.SequenceEqual(current.ReasonForVisitCode, StringComparer.Ordinal) == true &&
        saved.AllergyStatus?.SequenceEqual(current.AllergyStatus, StringComparer.Ordinal) == true &&
        SameCodes(saved.SymptomCodes, current.SymptomCodes) &&
        SameCodes(saved.ChronicConditions, current.ChronicConditions) &&
        SameCodes(saved.CurrentMedications, current.CurrentMedications) &&
        SameCodes(saved.Allergies, current.Allergies);

    private static bool SameCodes(IReadOnlyList<string>? saved, IReadOnlyList<string> current) =>
        saved is not null && saved.Count == current.Count &&
        saved.OrderBy(code => code, StringComparer.Ordinal)
            .SequenceEqual(current.OrderBy(code => code, StringComparer.Ordinal), StringComparer.Ordinal);

    private static bool IsCode(string? code) => code is { Length: >= 1 and <= 100 } &&
        code.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-');
}
