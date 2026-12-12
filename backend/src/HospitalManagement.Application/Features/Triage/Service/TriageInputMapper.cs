using HospitalManagement.Domain.AppointmentRequests.Aggregates;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Domain.Triage.ValueObjects;

namespace HospitalManagement.Application.Features.Triage.Services;

internal sealed class TriageInputMapper(TriageOptions options)
{
    internal bool HasReviewedConfiguration =>
        !string.IsNullOrWhiteSpace(options.MappingVersion) &&
        !string.IsNullOrWhiteSpace(options.EmergencyPolicyVersion) &&
        !string.IsNullOrWhiteSpace(options.EmergencyGuidance) &&
        !string.IsNullOrWhiteSpace(options.ModelCompatibilityEvidence) &&
        !string.IsNullOrWhiteSpace(options.ModelId) && !string.IsNullOrWhiteSpace(options.ModelVersion) &&
        options.EmergencyRules.Length > 0 && options.EmergencyRules.All(rule =>
            rule.CatalogueId != Guid.Empty && IsCode(rule.RuleId)) &&
        options.CatalogueMappings.Length > 0 && options.CatalogueMappings.All(mapping =>
            Enum.IsDefined(mapping.Category) && mapping.CatalogueId != Guid.Empty && IsCode(mapping.Code)) &&
        options.CatalogueMappings.Select(mapping => (mapping.Category, mapping.CatalogueId)).Distinct().Count() ==
            options.CatalogueMappings.Length &&
        options.VisitTypes.Values.All(IsCode) && options.AllergyStatuses.Values.All(IsCode);

    internal (TriageInputSnapshot? Input, string? BlockReason) Map(AppointmentRequest request, int age)
    {
        var visit = request.VisitDetails;
        var clinical = request.ClinicalContext.Selections;
        var allergies = clinical.Allergies;
        if (visit.Selections.Symptoms.OtherText is not null)
            return (null, "free_text_symptoms_require_review");

        if (visit.Selections.Reason.OtherText is not null || clinical.MedicalHistory.OtherText is not null ||
            clinical.CurrentMedications.OtherText is not null || allergies.Selection.OtherText is not null)
            return (null, "unmapped_clinical_input");

        if (age is < 0 or > 120 || visit.DurationInDays is not (>= 0 and <= 36500) ||
            visit.VisitType is null || allergies.Status is null)
            return (null, "missing_or_invalid_required_input");

        if (!options.VisitTypes.TryGetValue(visit.VisitType.Value, out var visitType) ||
            !options.AllergyStatuses.TryGetValue(allergies.Status.Value, out var allergyStatus))
            return (null, "unmapped_clinical_input");

        var reason = Codes(visit.Selections.Reason, ClinicalCatalogueCategory.ReasonForVisit);
        var symptoms = Codes(visit.Selections.Symptoms, ClinicalCatalogueCategory.Symptoms);
        var history = Codes(clinical.MedicalHistory, ClinicalCatalogueCategory.MedicalHistory);
        var medications = Codes(clinical.CurrentMedications, ClinicalCatalogueCategory.CurrentMedications);
        var allergyCodes = Codes(allergies.Selection, ClinicalCatalogueCategory.Allergies);
        if (reason is null || symptoms is null || history is null || medications is null || allergyCodes is null)
            return (null, "unmapped_clinical_input");

        if (reason.Length != 1 || symptoms.Length > 50 || history.Length > 50 ||
            medications.Length > 100 || allergyCodes.Length > 50 ||
            !SupportsEmpty(symptoms, "symptom_codes") || !SupportsEmpty(history, "chronic_conditions") ||
            !SupportsEmpty(medications, "current_medications") || !SupportsEmpty(allergyCodes, "allergies"))
            return (null, "unsupported_model_input");

        return (new(age, reason, symptoms, visit.DurationInDays.Value, history, medications,
            [allergyStatus], allergyCodes, visitType), null);
    }

    private string[]? Codes(ClinicalSelection selection, ClinicalCatalogueCategory category)
    {
        var codes = new List<string>();
        foreach (var item in selection.Options)
        {
            var match = options.CatalogueMappings.FirstOrDefault(mapping =>
                mapping.Category == category && mapping.CatalogueId == item.Id);
            if (match is null) return null;
            if (!codes.Contains(match.Code, StringComparer.Ordinal)) codes.Add(match.Code);
        }

        return codes.ToArray();
    }

    private bool SupportsEmpty(string[] codes, string feature) =>
        codes.Length > 0 || options.ReviewedEmptyListFeatures.Contains(feature, StringComparer.Ordinal);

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
