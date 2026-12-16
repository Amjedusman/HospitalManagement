using System.Globalization;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Domain.AppointmentRequests.Aggregates;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Requests;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.AppointmentRequests.Rules;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Domain.PortalConfiguration.Rules;
using HospitalManagement.Domain.PortalConfiguration.ValueObjects;

namespace HospitalManagement.Application.Features.AppointmentRequests.Services;

internal sealed class AppointmentRequestValidation
{
    private readonly Dictionary<string, string[]> _errors = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, string[]> Errors => _errors;

    public ValidatedAppointmentRequest? Validate(
        AppointmentRequestInput input, bool submitting, PortalSchedulingRules rules, DateTimeOffset now,
        AppointmentRequest? existing, IReadOnlyDictionary<Guid, ClinicalCatalogueEntry> catalogue)
    {
        var visit = input.VisitDetails;
        var clinical = input.ClinicalContext;
        var preferences = input.AppointmentPreferences;

        if (visit is null) Add("visitDetails", "Provide visit details.");
        if (clinical is null) Add("clinicalContext", "Provide the clinical context section.");
        if (preferences is null) Add("appointmentPreferences", "Provide the appointment preferences section.");

        var reasonInput = visit?.ReasonSelection;
        var reasonIds = reasonInput?.CatalogueId is { } reasonId ? new[] { reasonId } : Array.Empty<Guid>();
        var reason = Selection(reasonInput is not null, reasonIds, reasonInput?.OtherText,
            ClinicalCatalogueCategory.ReasonForVisit, "visitDetails.reasonSelection", 500,
            existing?.VisitDetails.Selections.Reason, catalogue, submitting);
        if (reasonIds.Length + (reason.OtherText is null ? 0 : 1) != 1)
        {
            Add("visitDetails.reasonSelection", "Select one reason or describe another reason.");
        }

        var symptoms = Selection(visit?.SymptomSelection, ClinicalCatalogueCategory.Symptoms,
            "visitDetails.symptomSelection", 2000, existing?.VisitDetails.Selections.Symptoms, catalogue, submitting);
        if ((visit?.SymptomSelection?.CatalogueIds?.Count ?? 0) == 0 && symptoms.OtherText is null)
        {
            Add("visitDetails.symptomSelection", "Select a symptom or describe another symptom.");
        }

        var visitType = EnumName<VisitType>(visit?.VisitType, "visitDetails.visitType", required: submitting);
        var onset = Date(visit?.SymptomOnset, "visitDetails.symptomOnset");
        if (onset > DateOnly.FromDateTime(now.UtcDateTime))
        {
            Add("visitDetails.symptomOnset", "Symptom onset cannot be in the future.");
        }

        if (visit?.DurationInDays is < 0)
        {
            Add("visitDetails.durationInDays", "Symptom duration cannot be negative.");
        }

        var medicalHistory = Selection(clinical?.MedicalHistorySelection, ClinicalCatalogueCategory.MedicalHistory,
            "clinicalContext.medicalHistorySelection", 2000, existing?.ClinicalContext.Selections.MedicalHistory,
            catalogue, submitting);
        var medications = Selection(clinical?.CurrentMedicationSelection, ClinicalCatalogueCategory.CurrentMedications,
            "clinicalContext.currentMedicationSelection", 2000, existing?.ClinicalContext.Selections.CurrentMedications,
            catalogue, submitting);

        var allergy = clinical?.AllergyReport;
        var allergyStatus = EnumName<AllergyReportStatus>(allergy?.Status, "clinicalContext.allergyReport.status", allowBlank: false);
        var allergies = Selection(allergy is not null, allergy?.CatalogueIds, allergy?.OtherText,
            ClinicalCatalogueCategory.Allergies, "clinicalContext.allergyReport", 1000,
            existing?.ClinicalContext.Selections.Allergies.Selection, catalogue, submitting);
        var reportsAllergies = (allergy?.CatalogueIds?.Count ?? 0) > 0 || allergies.OtherText is not null;
        if (allergy is not null && (allergyStatus == AllergyReportStatus.Reported) != reportsAllergies)
        {
            Add("clinicalContext.allergyReport", allergyStatus == AllergyReportStatus.Reported
                ? "Select an allergy or describe another allergy."
                : "Only reported allergies can include selections or Other text.");
        }

        var pregnancyStatus = EnumName<PregnancyStatus>(clinical?.PregnancyStatus, "clinicalContext.pregnancyStatus", allowBlank: false);

        const string earliestField = "appointmentPreferences.earliestDate";
        const string latestField = "appointmentPreferences.latestDate";
        var earliest = Date(preferences?.EarliestDate, earliestField, required: submitting);
        var latest = Date(preferences?.LatestDate, latestField);
        if (earliest > latest)
        {
            Add(latestField, "Latest date cannot be before earliest date.");
        }

        var timeOfDay = EnumName<PreferredTimeOfDay>(
            preferences?.PreferredTimeOfDay, "appointmentPreferences.preferredTimeOfDay");
        var doctorlessVisit = visitType is { } type && !VisitTypeResourceRule.RequiresDoctor(type);
        var doctorId = doctorlessVisit ? null : PreferenceId(preferences?.PreferredDoctorId, "appointmentPreferences.preferredDoctorId");
        var facilityId = PreferenceId(preferences?.PreferredFacilityId, "appointmentPreferences.preferredFacilityId");
        var department = doctorlessVisit ? null : preferences?.Department?.Trim();
        if (department?.Length == 0) department = null;
        if (department?.Length > HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates.Doctor.DepartmentMaxLength)
            Add("appointmentPreferences.department", "Enter a department of 100 characters or fewer.");
        if (doctorId.HasValue && (!facilityId.HasValue || department is null))
            Add("appointmentPreferences.preferredDoctorId", "Select a facility and department before selecting a doctor.");

        if (submitting)
        {
            if (!facilityId.HasValue)
                Add("appointmentPreferences.preferredFacilityId", "Select a facility.");
            if (!doctorlessVisit && visitType.HasValue)
            {
                if (department is null)
                    Add("appointmentPreferences.department", "Select a department.");
                if (!doctorId.HasValue && !_errors.ContainsKey("appointmentPreferences.preferredDoctorId"))
                    Add("appointmentPreferences.preferredDoctorId", "Select a doctor.");
            }
            CheckBookingDate(earliest, earliestField, rules, now);
            CheckBookingDate(latest, latestField, rules, now);
            if (input.TriageConsentGranted != true)
            {
                Add("triageConsentGranted", "Give consent to automated triage before submitting.");
            }

            if (input is not SubmitAppointmentRequestInput { AccuracyConfirmed: true })
            {
                Add("accuracyConfirmed", "Confirm that the information is accurate.");
            }
        }

        if (_errors.Count > 0)
        {
            return null;
        }

        return new(
            new(new VisitSelections(reason, symptoms), visit?.DurationInDays, onset, visitType),
            new(new ClinicalContextSelections(medicalHistory, medications, new AllergyReport(allergyStatus, allergies)),
                pregnancyStatus),
            new(earliest, latest, timeOfDay ?? PreferredTimeOfDay.Any, doctorId, facilityId, department));
    }

    private ClinicalSelection Selection(
        AppointmentSelectionInput? input, ClinicalCatalogueCategory category, string field, int limit,
        ClinicalSelection? previous, IReadOnlyDictionary<Guid, ClinicalCatalogueEntry> catalogue, bool submitting) =>
        Selection(input is not null, input?.CatalogueIds, input?.OtherText, category, field, limit, previous,
            catalogue, submitting);

    private ClinicalSelection Selection(
        bool supplied, IReadOnlyList<Guid>? ids, string? otherText, ClinicalCatalogueCategory category, string field,
        int limit, ClinicalSelection? previous, IReadOnlyDictionary<Guid, ClinicalCatalogueEntry> catalogue,
        bool submitting)
    {
        if (!supplied) Add(field, "Provide this section, even when it is unanswered.");

        var text = string.IsNullOrWhiteSpace(otherText) ? null : otherText.Trim();
        if (text?.Length > limit) Add(field + ".otherText", $"Enter {limit} characters or fewer.");

        var selected = new List<ClinicalOptionSnapshot>();
        var seen = new HashSet<Guid>();
        foreach (var id in ids ?? Array.Empty<Guid>())
        {
            if (!seen.Add(id))
            {
                Add(field, "Select each option only once.");
                continue;
            }

            var saved = previous?.Options.FirstOrDefault(option => option.Id == id);
            if (catalogue.TryGetValue(id, out var entry) && entry.Category == category && entry.IsActive)
            {
                selected.Add(saved ?? entry.Snapshot);
            }
            else if (!submitting && saved is not null)
            {
                selected.Add(saved);
            }
            else
            {
                Add(field, "Remove or replace unavailable catalogue options.");
            }
        }

        return new ClinicalSelection(selected, text);
    }

    private DateOnly? Date(string? input, string field, bool required = false)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            if (required) Add(field, "Select a date.");
            return null;
        }

        if (DateOnly.TryParseExact(input, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return date;
        }

        Add(field, "Enter a date in YYYY-MM-DD format.");
        return null;
    }

    private TEnum? EnumName<TEnum>(string? input, string field, bool required = false, bool allowBlank = true)
        where TEnum : struct, Enum
    {
        if (input is null || (allowBlank && string.IsNullOrWhiteSpace(input)))
        {
            if (required) Add(field, "Select a value.");
            return null;
        }

        if (Enum.GetNames<TEnum>().Contains(input, StringComparer.Ordinal))
        {
            return Enum.Parse<TEnum>(input);
        }

        Add(field, "Select a supported value.");
        return null;
    }

    private Guid? PreferenceId(string? input, string field)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        if (Guid.TryParse(input, out var id) && id != Guid.Empty) return id;

        Add(field, "Select a valid preference.");
        return null;
    }

    private void CheckBookingDate(DateOnly? date, string field, PortalSchedulingRules rules, DateTimeOffset now)
    {
        if (date is { } value && !PortalSchedulingRule.IsWithinBookingWindow(rules, now, value))
        {
            Add(field, "Select a date within the portal booking window.");
        }
    }

    private void Add(string field, string error) =>
        _errors[field] = _errors.TryGetValue(field, out var current) ? [.. current, error] : [error];
}

internal sealed record ValidatedAppointmentRequest(
    VisitDetails Visit, ClinicalContext Clinical, AppointmentPreferences Preferences);
