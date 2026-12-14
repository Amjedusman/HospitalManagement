using System.Text.Json.Serialization;

namespace HospitalManagement.Application.Features.AppointmentRequests.DTO.Requests;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record AppointmentRequestInput(
    AppointmentVisitInput? VisitDetails,
    AppointmentClinicalInput? ClinicalContext,
    AppointmentPreferencesInput? AppointmentPreferences,
    bool? TriageConsentGranted);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record SubmitAppointmentRequestInput(
    AppointmentVisitInput? VisitDetails,
    AppointmentClinicalInput? ClinicalContext,
    AppointmentPreferencesInput? AppointmentPreferences,
    bool? TriageConsentGranted,
    bool? AccuracyConfirmed)
    : AppointmentRequestInput(VisitDetails, ClinicalContext, AppointmentPreferences, TriageConsentGranted);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AppointmentVisitInput(
    AppointmentReasonSelectionInput? ReasonSelection, AppointmentSelectionInput? SymptomSelection,
    int? DurationInDays, string? SymptomOnset, string? VisitType);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AppointmentClinicalInput(
    AppointmentSelectionInput? MedicalHistorySelection, AppointmentSelectionInput? CurrentMedicationSelection,
    AppointmentAllergyReportInput? AllergyReport, string? PregnancyStatus);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AppointmentReasonSelectionInput(Guid? CatalogueId, string? OtherText);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AppointmentSelectionInput(IReadOnlyList<Guid>? CatalogueIds, string? OtherText);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AppointmentAllergyReportInput(string? Status, IReadOnlyList<Guid>? CatalogueIds, string? OtherText);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record AppointmentPreferencesInput(
    string? EarliestDate, string? LatestDate, string? PreferredTimeOfDay,
    string? PreferredDoctorId, string? PreferredFacilityId, string? Department = null);
