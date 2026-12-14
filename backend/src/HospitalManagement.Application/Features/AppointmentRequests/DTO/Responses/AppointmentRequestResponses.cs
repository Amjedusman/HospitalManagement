using System.Text.Json.Serialization;
using HospitalManagement.Application.Features.Scheduling.DTO.Responses;

namespace HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;

public sealed record AppointmentRequestSummary(
    Guid RequestId, string Status, string ReasonForVisit, DateTimeOffset UpdatedAt, DateTimeOffset? SubmittedAt);

public sealed record AppointmentRequestStatusResponse(
    Guid RequestId, string Status, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, DateTimeOffset? SubmittedAt,
    string? TriageMessage = null, string? TriageOutcome = null, string? EmergencyGuidance = null,
    string? UrgencyBand = null, string? PatientStage = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateTimeOffset? AnotherSlotRequestedAt = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PatientProposalSummary? Proposal = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ConfirmedAppointmentSummary? Appointment = null,
    bool ProposalPending = false,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ProposalDiagnostic = null);

public sealed record AppointmentRequestDetails(
    Guid RequestId, string Status, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, DateTimeOffset? SubmittedAt,
    AppointmentVisitResponse VisitDetails, AppointmentClinicalDetailResponse ClinicalContext,
    AppointmentPreferencesResponse AppointmentPreferences, bool TriageConsentGranted);

public sealed record AppointmentRequestWriteResponse(
    Guid RequestId, string Status, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, DateTimeOffset? SubmittedAt,
    AppointmentVisitResponse VisitDetails, AppointmentClinicalResponse ClinicalContext,
    AppointmentPreferencesResponse AppointmentPreferences, bool TriageConsentGranted, string? TriageMessage = null);

public sealed record AppointmentVisitResponse(
    AppointmentReasonResponse ReasonSelection, AppointmentSelectionResponse SymptomSelection,
    int? DurationInDays, DateOnly? SymptomOnset, string? VisitType);

public sealed record AppointmentReasonResponse(AppointmentCatalogueChoice? Option, string? OtherText);

public sealed record AppointmentSelectionResponse(IReadOnlyList<AppointmentCatalogueChoice> Options, string? OtherText);

public sealed record AppointmentAllergyResponse(
    string? Status, IReadOnlyList<AppointmentCatalogueChoice> Options, string? OtherText);

public sealed record AppointmentClinicalResponse(
    AppointmentSelectionResponse MedicalHistorySelection,
    AppointmentSelectionResponse CurrentMedicationSelection,
    AppointmentAllergyResponse AllergyReport);

public sealed record AppointmentClinicalDetailResponse(
    AppointmentSelectionResponse MedicalHistorySelection,
    AppointmentSelectionResponse CurrentMedicationSelection,
    AppointmentAllergyResponse AllergyReport,
    string? PregnancyStatus);

public sealed record AppointmentCatalogueChoice(Guid Id, string Name);

public sealed record AppointmentCatalogueOption(Guid Id, string Name, string? Description);

public sealed record AppointmentCataloguePage(IReadOnlyList<AppointmentCatalogueOption> Items, int Page, bool HasMore);

public sealed record AppointmentPreferencesResponse(
    DateOnly? EarliestDate, DateOnly? LatestDate, string PreferredTimeOfDay,
    Guid? PreferredDoctorId, Guid? PreferredFacilityId, string? Department = null,
    string? PreferredDoctorName = null, string? PreferredFacilityName = null);

public sealed record AppointmentRequestPreferenceOptions(IReadOnlyList<FacilityOption> Facilities);

public sealed record AppointmentDoctorOption(Guid Id, string FirstName, string LastName, string Department);
