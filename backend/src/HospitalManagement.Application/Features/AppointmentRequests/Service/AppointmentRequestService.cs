using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Requests;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Application.Features.AppointmentRequests.Interfaces;
using HospitalManagement.Application.Features.Appointments.Services;
using HospitalManagement.Domain.Appointments.Enums;
using HospitalManagement.Application.Features.Scheduling.Interfaces;
using HospitalManagement.Application.Features.Triage;
using HospitalManagement.Application.Features.Triage.Services;
using HospitalManagement.Domain.AppointmentRequests.Aggregates;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;
using HospitalManagement.Domain.UserAccounts.Enums;

namespace HospitalManagement.Application.Features.AppointmentRequests.Services;

internal sealed class AppointmentRequestService(
    IAuthRepository accounts,
    IPatientProfileRepository _patientProfileRepository,
    IAppointmentRequestRepository _appointmentRequestRepository,
    IPortalSettingsRepository _portalSettingsRepository,
    IAppointmentPreferenceRepository _appointmentPreferenceRepository,
    IClinicianFacilityService facilities,
    IAppointmentClinicalCatalogueRepository catalogue,
    ITriageAssessmentRepository assessments,
    IAppointmentConfirmationRepository confirmations,
    TriageOptions triageOptions,
    AppointmentRequestOptions options,
    IUnitOfWork unitOfWork, AppointmentProposalOptions? proposalOptions = null, TimeProvider? clock = null) : IAppointmentRequestService
{
    public Task<AppointmentRequestResult<AppointmentRequestWriteResponse>> CreateDraftAsync(
        Guid accountId, AppointmentRequestInput input, CancellationToken cancellationToken) =>
        WriteAsync(accountId, null, input, submitting: false, cancellationToken);

    public Task<AppointmentRequestResult<AppointmentRequestWriteResponse>> UpdateDraftAsync(
        Guid accountId, Guid requestId, AppointmentRequestInput input, CancellationToken cancellationToken) =>
        WriteAsync(accountId, requestId, input, submitting: false, cancellationToken);

    public Task<AppointmentRequestResult<AppointmentRequestWriteResponse>> SubmitAsync(
        Guid accountId, Guid? requestId, SubmitAppointmentRequestInput input, CancellationToken cancellationToken) =>
        WriteAsync(accountId, requestId, input, submitting: true, cancellationToken);

    public async Task<AppointmentRequestResult<IReadOnlyList<AppointmentRequestSummary>>> ListAsync(
        Guid accountId, CancellationToken cancellationToken)
    {
        var (outcome, patientId) = await ResolvePatientAsync(accountId, cancellationToken);
        if (outcome != AppointmentRequestOutcome.Success) return new(outcome);

        var owned = await _appointmentRequestRepository.ListOwnedAsync(patientId, cancellationToken);
        var summaries = owned.Select(request => new AppointmentRequestSummary(
            request.Id, request.Status.ToString(), ReasonLabel(request.VisitDetails.Selections.Reason),
            request.UpdatedAt, request.SubmittedAt)).ToArray();
        return new(AppointmentRequestOutcome.Success, summaries);
    }

    public async Task<AppointmentRequestResult<AppointmentRequestDetails>> GetAsync(
        Guid accountId, Guid requestId, CancellationToken cancellationToken)
    {
        var (outcome, request) = await FindOwnedRequestAsync(accountId, requestId, cancellationToken);
        if (request is null) return new(outcome);

        var details = ToDetails(request);
        var preferences = details.AppointmentPreferences;
        var doctorName = preferences.PreferredDoctorId is { } doctorId
            ? await _appointmentPreferenceRepository.FindDoctorNameAsync(doctorId, cancellationToken) : null;
        var facilityName = preferences.PreferredFacilityId is { } facilityId
            ? await _appointmentPreferenceRepository.FindFacilityNameAsync(facilityId, cancellationToken) : null;
        return new(outcome, details with
        {
            AppointmentPreferences = preferences with { PreferredDoctorName = doctorName, PreferredFacilityName = facilityName }
        });
    }

    public async Task<AppointmentRequestResult<AppointmentRequestStatusResponse>> GetStatusAsync(
        Guid accountId, Guid requestId, CancellationToken cancellationToken)
    {
        var (outcome, request) = await FindOwnedRequestAsync(accountId, requestId, cancellationToken);
        if (request is null) return new(outcome);

        var assessment = request.Status is AppointmentRequestStatus.Triaged
            or AppointmentRequestStatus.Referred
            or AppointmentRequestStatus.ProposalSent
            ? await assessments.FindAsync(request.Id, forUpdate: false, cancellationToken)
            : null;
        var now = (clock ?? TimeProvider.System).GetUtcNow();
        var linked = request.Status == AppointmentRequestStatus.Accepted
            ? await confirmations.FindLinkedAsync(request.Id, cancellationToken) : null;
        var hasConfirmedAppointment = request.Status == AppointmentRequestStatus.Accepted &&
            AppointmentProposalResponseService.IsConfirmedFor(linked, request.PatientId);
        var response = PatientTriageStatus.ToResponse(request, assessment, triageOptions.Enabled, now, hasConfirmedAppointment);
        if (linked is not null && linked.PatientId == request.PatientId)
        {
            var slot = await confirmations.ReadSlotAsync(linked.FacilityId, linked.DoctorId, linked.NurseId, linked.RoomId,
                linked.Schedule.Start, linked.Schedule.End, cancellationToken);
            var cutoff = AppointmentCancellationService.Cutoff(linked);
            return new(outcome, response with
            {
                UpdatedAt = linked.UpdatedAt > response.UpdatedAt ? linked.UpdatedAt : response.UpdatedAt,
                PatientStage = linked.Status == AppointmentStatus.Cancelled ? "AppointmentCancelled" : response.PatientStage,
                Appointment = new(linked.Id, linked.ConfirmedAt, slot, linked.Status.ToString(), linked.CancelledAt, cutoff,
                    linked.Status == AppointmentStatus.Confirmed && now <= cutoff)
            });
        }

        if (response.UrgencyBand == "Emergency") return new(outcome, response);
        if (request.Proposal is not { } proposal)
        {
            var markedPending = request.ProposalDiagnostic?.StartsWith("pending:", StringComparison.Ordinal) == true;
            var pending = request.Status == AppointmentRequestStatus.Triaged &&
                response.UrgencyBand is ("Routine" or "Soon" or "Urgent") &&
                ((markedPending && now - request.UpdatedAt < TimeSpan.FromMinutes(1)) ||
                 (request.ProposalDiagnostic is null && request.TriagedAt is { } triaged &&
                  now - triaged < TimeSpan.FromMinutes(1)));
            var diagnostic = request.ProposalDiagnostic switch
            {
                "no_suitable_candidate" => "No suitable appointment slot is currently available.",
                "scheduling_unavailable" => "Appointment scheduling is temporarily unavailable.",
                _ when markedPending && !pending => "Appointment scheduling did not finish. You can refresh the request status.",
                _ => null
            };
            return new(outcome, response with { ProposalPending = pending, ProposalDiagnostic = diagnostic });
        }

        var requested = request.AnotherSlotRequestedAt.HasValue;
        var elapsed = proposal.IsExpired(now);
        var canRespond = !requested && linked is null && request.Status == AppointmentRequestStatus.ProposalSent &&
            proposal.Status == ProposalStatus.Pending && !elapsed;
        var canAccept = canRespond && (proposalOptions is null ||
            (AppointmentProposalPolicy.SavedSchedulingBand(PatientTriageStatus.LatestEntry(assessment),
                request.LatestTriageDecision) is { } band && band != HospitalManagement.Domain.Triage.Enums.UrgencyBand.Emergency &&
             request.VisitDetails.VisitType is { } visitType &&
             AppointmentProposalPolicy.TryReadRequirements(proposalOptions, visitType, out _, out var duration, band) &&
             proposal.End - proposal.Start == duration));
        var stage = requested ? "AnotherSlotRequested"
            : elapsed || proposal.Status == ProposalStatus.Expired ? "AppointmentProposalExpired" : response.PatientStage;
        var offer = await confirmations.ReadSlotAsync(proposal.FacilityId, proposal.DoctorId, proposal.NurseId, proposal.RoomId,
            proposal.Start, proposal.End, cancellationToken);
        return new(outcome, response with
        {
            PatientStage = stage,
            AnotherSlotRequestedAt = request.AnotherSlotRequestedAt,
            Proposal = new(offer, elapsed ? nameof(ProposalStatus.Expired) : proposal.Status.ToString(), proposal.ExpiresAt,
                canAccept, canRespond, !requested && linked is null && request.CanRequestAnotherSlot(), proposal.RejectionReason)
        });
    }

    public async Task<AppointmentRequestResult<AppointmentRequestPreferenceOptions>> GetOptionsAsync(
        Guid accountId, CancellationToken cancellationToken)
    {
        var (outcome, _) = await ResolvePatientAsync(accountId, cancellationToken);
        if (outcome != AppointmentRequestOutcome.Success) return new(outcome);

        return new(AppointmentRequestOutcome.Success, new(await facilities.ListAsync(cancellationToken)));
    }

    public async Task<AppointmentRequestResult<IReadOnlyList<AppointmentDoctorOption>>> GetDoctorOptionsAsync(
        Guid accountId, Guid? facilityId, string? department, CancellationToken cancellationToken)
    {
        var (outcome, _) = await ResolvePatientAsync(accountId, cancellationToken);
        if (outcome != AppointmentRequestOutcome.Success) return new(outcome);

        var errors = new Dictionary<string, string[]>();
        var name = department?.Trim();
        if (string.IsNullOrEmpty(name) ||
            name.Length > Doctor.DepartmentMaxLength)
            errors["department"] = ["Select a department of 100 characters or fewer."];
        if (facilityId is not { } id || id == Guid.Empty ||
            !await _appointmentPreferenceRepository.FacilityExistsAsync(id, cancellationToken))
            errors["facilityId"] = ["Select an existing facility."];
        if (errors.Count > 0) return new(AppointmentRequestOutcome.Invalid, Errors: errors);

        return new(AppointmentRequestOutcome.Success,
            await _appointmentPreferenceRepository.FindDoctorsAsync(facilityId!.Value, name!, cancellationToken));
    }

    public async Task<AppointmentRequestResult<AppointmentCataloguePage>> SearchCatalogueAsync(
        Guid accountId, string? category, string? search, int page, CancellationToken cancellationToken)
    {
        var (outcome, _) = await ResolvePatientAsync(accountId, cancellationToken);
        if (outcome != AppointmentRequestOutcome.Success) return new(outcome);

        var errors = new Dictionary<string, string[]>();
        var term = search?.Trim() ?? "";
        var knownCategory = category is not null &&
            Enum.GetNames<ClinicalCatalogueCategory>().Contains(category, StringComparer.Ordinal);

        if (!knownCategory) errors["category"] = ["Select a supported catalogue category."];
        if (page < 1 || page > int.MaxValue / 25) errors["page"] = ["Select a valid page number."];
        if (term.Length > 100) errors["q"] = ["Use at most 100 characters to search."];
        if (errors.Count > 0) return new(AppointmentRequestOutcome.Invalid, Errors: errors);

        var parsedCategory = Enum.Parse<ClinicalCatalogueCategory>(category!);
        var results = await catalogue.SearchAsync(parsedCategory, term, page, cancellationToken);
        return new(AppointmentRequestOutcome.Success, results);
    }

    private async Task<(AppointmentRequestOutcome Outcome, AppointmentRequest? Request)> FindOwnedRequestAsync(
        Guid accountId, Guid requestId, CancellationToken cancellationToken)
    {
        var (outcome, patientId) = await ResolvePatientAsync(accountId, cancellationToken);
        if (outcome != AppointmentRequestOutcome.Success) return (outcome, null);

        var request = await _appointmentRequestRepository.FindOwnedAsync(patientId, requestId, cancellationToken);
        return request is null
            ? (AppointmentRequestOutcome.NotFound, null)
            : (AppointmentRequestOutcome.Success, request);
    }

    private async Task<AppointmentRequestResult<AppointmentRequestWriteResponse>> WriteAsync(
        Guid accountId, Guid? requestId, AppointmentRequestInput input, bool submitting,
        CancellationToken cancellationToken)
    {
        var (outcome, patientId) = await ResolvePatientAsync(accountId, cancellationToken);
        if (outcome != AppointmentRequestOutcome.Success) return new(outcome);

        if (requestId is not { } id)
        {
            return await ValidateAndSaveAsync(patientId, null, input, submitting, cancellationToken);
        }

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        var committed = false;
        try
        {
            var existing = await _appointmentRequestRepository.FindOwnedForUpdateAsync(patientId, id, cancellationToken);
            if (existing is null) return new(AppointmentRequestOutcome.NotFound);
            if (existing.Status != AppointmentRequestStatus.Draft) return new(AppointmentRequestOutcome.Conflict);

            var result = await ValidateAndSaveAsync(patientId, existing, input, submitting, cancellationToken);
            if (result.Outcome == AppointmentRequestOutcome.Success)
            {
                await unitOfWork.CommitTransactionAsync(cancellationToken);
                committed = true;
            }

            return result;
        }
        finally
        {
            if (!committed) await unitOfWork.RollbackTransactionAsync(CancellationToken.None);
        }
    }

    private async Task<AppointmentRequestResult<AppointmentRequestWriteResponse>> ValidateAndSaveAsync(
        Guid patientId, AppointmentRequest? existing, AppointmentRequestInput input, bool submitting,
        CancellationToken cancellationToken)
    {
        var settings = options.PortalSettingsId is { } settingsId
            ? await _portalSettingsRepository.FindByIdAsync(settingsId, cancellationToken)
            : null;
        if (settings is null) return new(AppointmentRequestOutcome.SettingsUnavailable);
        if (!settings.FeatureFlags.OnlineAppointmentRequestsEnabled) return new(AppointmentRequestOutcome.Disabled);

        var entries = await catalogue.FindByIdsAsync(CollectCatalogueIds(input), cancellationToken);
        var validator = new AppointmentRequestValidation();
        var values = validator.Validate(input, submitting, settings.SchedulingRules, DateTimeOffset.UtcNow,
            existing, entries);
        if (values is null) return new(AppointmentRequestOutcome.Invalid, Errors: validator.Errors);

        var preferences = values.Preferences;
        if (preferences.PreferredFacilityId is { } facilityId)
        {
            if (!await _appointmentPreferenceRepository.FacilityExistsAsync(facilityId, cancellationToken))
                return new(AppointmentRequestOutcome.Invalid, Errors: new Dictionary<string, string[]>
                {
                    ["appointmentPreferences.preferredFacilityId"] = ["Select an existing facility."]
                });

            if (preferences.PreferredDoctorId is { } doctorId && preferences.Department is { } department &&
                !await _appointmentPreferenceRepository.MatchesDoctorAsync(facilityId, department, doctorId, cancellationToken))
                return new(AppointmentRequestOutcome.Invalid, Errors: new Dictionary<string, string[]>
                {
                    ["appointmentPreferences.preferredDoctorId"] = ["Select an active doctor assigned to this facility and department."]
                });
        }

        var consent = (input.TriageConsentGranted, existing?.TriageConsent) switch
        {
            (true, { IsGranted: true } previousConsent) => previousConsent,
            (true, _) => TriageConsent.Granted(),
            _ => TriageConsent.NotGranted()
        };

        var request = existing ?? new AppointmentRequest(patientId, values.Visit, values.Clinical, values.Preferences, consent);
        if (existing is not null)
        {
            request.UpdateDraft(values.Visit, values.Clinical, values.Preferences, consent);
        }

        if (submitting)
        {
            request.Submit();
            request.StartValidation();
            request.RecordValidationOutcome(true);
        }

        if (existing is null) _appointmentRequestRepository.Add(request);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new(AppointmentRequestOutcome.Success, ToWriteResponse(request));
    }

    private async Task<(AppointmentRequestOutcome Outcome, Guid PatientId)> ResolvePatientAsync(
        Guid accountId, CancellationToken cancellationToken)
    {
        var account = await accounts.GetByIdAsync(accountId, cancellationToken);
        if (account is not { IsActive: true, Role: UserRole.Patient })
        {
            return (AppointmentRequestOutcome.Forbidden, Guid.Empty);
        }

        var patient = await _patientProfileRepository.FindByUserAccountIdAsync(accountId, cancellationToken);
        return patient is null
            ? (AppointmentRequestOutcome.NotFound, Guid.Empty)
            : (AppointmentRequestOutcome.Success, patient.Id);
    }

    private static Guid[] CollectCatalogueIds(AppointmentRequestInput input)
    {
        var clinical = input.ClinicalContext;
        var ids = new HashSet<Guid>(input.VisitDetails?.SymptomSelection?.CatalogueIds ?? Array.Empty<Guid>());
        if (input.VisitDetails?.ReasonSelection?.CatalogueId is { } reasonId) ids.Add(reasonId);
        if (clinical?.MedicalHistorySelection?.CatalogueIds is { } history) ids.UnionWith(history);
        if (clinical?.CurrentMedicationSelection?.CatalogueIds is { } medications) ids.UnionWith(medications);
        if (clinical?.AllergyReport?.CatalogueIds is { } allergies) ids.UnionWith(allergies);
        return ids.ToArray();
    }

    private static AppointmentRequestDetails ToDetails(AppointmentRequest request)
    {
        var saved = ToWriteResponse(request);
        return new(saved.RequestId, saved.Status, saved.CreatedAt, saved.UpdatedAt, saved.SubmittedAt,
            saved.VisitDetails, new(saved.ClinicalContext.MedicalHistorySelection,
                saved.ClinicalContext.CurrentMedicationSelection, saved.ClinicalContext.AllergyReport,
                request.ClinicalContext.PregnancyStatus?.ToString()),
            saved.AppointmentPreferences, saved.TriageConsentGranted);
    }

    private static AppointmentRequestWriteResponse ToWriteResponse(AppointmentRequest request)
    {
        var visit = request.VisitDetails;
        var reason = visit.Selections.Reason;
        var clinical = request.ClinicalContext.Selections;
        var allergy = clinical.Allergies;
        var preferred = request.AppointmentPreferences;

        return new(
            request.Id, request.Status.ToString(), request.CreatedAt, request.UpdatedAt, request.SubmittedAt,
            new(new(reason.Options.Count == 0 ? null : new AppointmentCatalogueChoice(
                    reason.Options[0].Id, reason.Options[0].Name), reason.OtherText),
                ToSelection(visit.Selections.Symptoms), visit.DurationInDays, visit.SymptomOnset,
                visit.VisitType?.ToString()),
            new(ToSelection(clinical.MedicalHistory), ToSelection(clinical.CurrentMedications),
                new(allergy.Status?.ToString(), ToChoices(allergy.Selection), allergy.Selection.OtherText)),
            new(preferred.EarliestDate, preferred.LatestDate, preferred.PreferredTimeOfDay.ToString(),
                preferred.PreferredDoctorId, preferred.PreferredFacilityId, preferred.Department),
            request.TriageConsent.IsGranted);
    }

    private static string ReasonLabel(ClinicalSelection reason) =>
        reason.Options.Count == 0 ? reason.OtherText! : reason.Options[0].Name;

    private static AppointmentSelectionResponse ToSelection(ClinicalSelection selection) =>
        new(ToChoices(selection), selection.OtherText);

    private static AppointmentCatalogueChoice[] ToChoices(ClinicalSelection selection) =>
        selection.Options.Select(option => new AppointmentCatalogueChoice(option.Id, option.Name)).ToArray();
}
