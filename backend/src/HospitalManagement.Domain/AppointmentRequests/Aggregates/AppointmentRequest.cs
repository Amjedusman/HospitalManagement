using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.AppointmentRequests.Exceptions;
using HospitalManagement.Domain.AppointmentRequests.Rules;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Domain.Triage.Enums;
using HospitalManagement.Domain.Triage.Rules;

namespace HospitalManagement.Domain.AppointmentRequests.Aggregates;

public sealed class AppointmentRequest
{
    public Guid Id { get; private set; }
    public Guid PatientId { get; private set; }
    public AppointmentRequestStatus Status { get; private set; }
    public VisitDetails VisitDetails { get; private set; } = null!;
    public ClinicalContext ClinicalContext { get; private set; } = null!;
    public AppointmentPreferences AppointmentPreferences { get; private set; } = null!;
    public TriageConsent TriageConsent { get; private set; } = null!;
    public AppointmentProposal? Proposal { get; private set; }
    public DateTimeOffset? AnotherSlotRequestedAt { get; private set; }
    public TriageDecision? LatestTriageDecision { get; private set; }
    public string? TriageModelVersion { get; private set; }
    public string? ValidationFailureReason { get; private set; }
    public string? TriageFailureReason { get; private set; }
    public string? ReferralReason { get; private set; }
    public string? CancellationReason { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? SubmittedAt { get; private set; }
    public DateTimeOffset? TriageStartedAt { get; private set; }
    public DateTimeOffset? TriagedAt { get; private set; }

    private AppointmentRequest()
    {
    }

    public AppointmentRequest(
        Guid patientId,
        VisitDetails visitDetails,
        ClinicalContext clinicalContext,
        AppointmentPreferences appointmentPreferences,
        TriageConsent triageConsent)
    {
        if (patientId == Guid.Empty)
        {
            throw new AppointmentRequestDomainException("Patient id is required.");
        }

        PatientId = patientId;
        VisitDetails = visitDetails ?? throw new ArgumentNullException(nameof(visitDetails));
        ClinicalContext = clinicalContext ?? throw new ArgumentNullException(nameof(clinicalContext));
        AppointmentPreferences = appointmentPreferences ?? throw new ArgumentNullException(nameof(appointmentPreferences));
        TriageConsent = triageConsent ?? throw new ArgumentNullException(nameof(triageConsent));

        Id = Guid.NewGuid();
        Status = AppointmentRequestStatus.Draft;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void UpdateDraft(
        VisitDetails visitDetails,
        ClinicalContext clinicalContext,
        AppointmentPreferences appointmentPreferences,
        TriageConsent triageConsent)
    {
        if (!AppointmentRequestTransitionRule.CanEditDraft(Status))
        {
            throw new AppointmentRequestDomainException("Only a draft request can be edited.");
        }

        VisitDetails = visitDetails ?? throw new ArgumentNullException(nameof(visitDetails));
        ClinicalContext = clinicalContext ?? throw new ArgumentNullException(nameof(clinicalContext));
        AppointmentPreferences = appointmentPreferences ?? throw new ArgumentNullException(nameof(appointmentPreferences));
        TriageConsent = triageConsent ?? throw new ArgumentNullException(nameof(triageConsent));
        Touch();
    }

    public void Submit()
    {
        if (!AppointmentRequestTransitionRule.CanSubmit(Status))
        {
            throw new AppointmentRequestDomainException("Only a draft request can be submitted.");
        }

        if (!TriageConsent.IsGranted)
        {
            throw new AppointmentRequestDomainException("Triage consent must be granted before submission.");
        }

        if (VisitDetails.VisitType is not { } visitType || !Enum.IsDefined(visitType))
        {
            throw new AppointmentRequestDomainException("A valid visit type is required before submission.");
        }

        if (!AppointmentPreferences.PreferredFacilityId.HasValue)
        {
            throw new AppointmentRequestDomainException("A facility is required before submission.");
        }

        if (VisitTypeResourceRule.RequiresDoctor(visitType) &&
            (!AppointmentPreferences.PreferredDoctorId.HasValue || AppointmentPreferences.Department is null))
        {
            throw new AppointmentRequestDomainException("A doctor and department are required for this visit type.");
        }

        Status = AppointmentRequestStatus.Submitted;
        SubmittedAt = DateTimeOffset.UtcNow;
        Touch();
    }

    public void StartValidation()
    {
        if (Status != AppointmentRequestStatus.Submitted)
        {
            throw new AppointmentRequestDomainException("Only a submitted request can enter validation.");
        }

        Status = AppointmentRequestStatus.UnderValidation;
        Touch();
    }

    public void RecordValidationOutcome(bool isValid, string? reason = null)
    {
        if (Status != AppointmentRequestStatus.UnderValidation)
        {
            throw new AppointmentRequestDomainException("Validation outcome can only be recorded while under validation.");
        }

        if (!isValid && string.IsNullOrWhiteSpace(reason))
        {
            throw new AppointmentRequestDomainException("A reason is required when validation fails.");
        }

        if (isValid)
        {
            Status = AppointmentRequestStatus.AwaitingTriage;
            ValidationFailureReason = null;
        }
        else
        {
            var trimmedReason = reason!.Trim();
            if (trimmedReason.Length > 500)
            {
                throw new AppointmentRequestDomainException("Validation failure reason cannot exceed 500 characters.");
            }

            Status = AppointmentRequestStatus.ValidationFailed;
            ValidationFailureReason = trimmedReason;
        }

        Touch();
    }

    public void MarkTriageUnavailable(string reason)
    {
        if (Status is not (AppointmentRequestStatus.AwaitingTriage or AppointmentRequestStatus.PendingManualTriage))
        {
            throw new AppointmentRequestDomainException("Triage can only be marked unavailable while awaiting triage.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new AppointmentRequestDomainException("A reason is required when triage is unavailable.");
        }

        var trimmedReason = reason.Trim();
        if (trimmedReason.Length > 500)
        {
            throw new AppointmentRequestDomainException("Triage failure reason cannot exceed 500 characters.");
        }

        Status = AppointmentRequestStatus.PendingManualTriage;
        TriageFailureReason = trimmedReason;
        Touch();
    }

    public void StartTriage()
    {
        if (Status is not (AppointmentRequestStatus.AwaitingTriage or AppointmentRequestStatus.PendingManualTriage))
        {
            throw new AppointmentRequestDomainException("Triage cannot be started in the current state.");
        }

        if (TriageStartedAt.HasValue)
        {
            throw new AppointmentRequestDomainException("Triage has already been started.");
        }

        TriageStartedAt = DateTimeOffset.UtcNow;
        Touch();
    }

    public void RecordTriageDecision(TriageDecision decision, string? modelVersion = null, UrgencyBand? urgency = null)
    {
        TriageDecisionPolicy.EnsureValidDecision(decision);
        if (urgency == UrgencyBand.Urgent && decision != TriageDecision.ReferToClinicalStaff)
            throw new AppointmentRequestDomainException("Urgent scheduling requires a saved clinical referral decision.");

        if (Status is not (AppointmentRequestStatus.AwaitingTriage
            or AppointmentRequestStatus.PendingManualTriage
            or AppointmentRequestStatus.Triaged))
        {
            throw new AppointmentRequestDomainException("A triage decision cannot be recorded in the current state.");
        }

        TriageStartedAt ??= DateTimeOffset.UtcNow;
        LatestTriageDecision = decision;
        TriageModelVersion = string.IsNullOrWhiteSpace(modelVersion) ? null : modelVersion.Trim();
        TriageFailureReason = null;
        TriagedAt = DateTimeOffset.UtcNow;

        if (TriageDecisionPolicy.RequiresClinicalReferral(decision) && urgency != UrgencyBand.Urgent)
        {
            Status = AppointmentRequestStatus.Referred;
            ReferralReason = "Triage decision requires clinical staff review.";
        }
        else
        {
            Status = AppointmentRequestStatus.Triaged;
            ReferralReason = null;
        }

        Touch();
    }

    public void ReferToClinicalStaff(string reason)
    {
        if (Status is not (AppointmentRequestStatus.AwaitingTriage
            or AppointmentRequestStatus.PendingManualTriage
            or AppointmentRequestStatus.Triaged))
        {
            throw new AppointmentRequestDomainException("The request cannot be referred in the current state.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new AppointmentRequestDomainException("A referral reason is required.");
        }

        var trimmedReason = reason.Trim();
        if (trimmedReason.Length > 500)
        {
            throw new AppointmentRequestDomainException("Referral reason cannot exceed 500 characters.");
        }

        Status = AppointmentRequestStatus.Referred;
        ReferralReason = trimmedReason;
        Touch();
    }

    public string? ProposalDiagnostic { get; private set; }

    public void RecordProposalDiagnostic(string? outcome)
    {
        if (Status == AppointmentRequestStatus.Triaged && Proposal is null && ProposalDiagnostic != outcome)
        {
            ProposalDiagnostic = outcome;
            Touch();
        }
    }

    public void CreateProposal(AppointmentProposal proposal, UrgencyBand? verifiedBand = null)
    {
        var canScheduleUrgent = Status == AppointmentRequestStatus.Triaged && verifiedBand == UrgencyBand.Urgent &&
            LatestTriageDecision == TriageDecision.ReferToClinicalStaff;
        if (verifiedBand == UrgencyBand.Emergency ||
            (!AppointmentRequestTransitionRule.CanCreateProposal(Status, LatestTriageDecision) && !canScheduleUrgent))
        {
            throw new AppointmentRequestDomainException("A proposal cannot be created in the current state.");
        }

        if (proposal is null)
        {
            throw new ArgumentNullException(nameof(proposal));
        }

        if (VisitDetails.VisitType is not { } visitType ||
            proposal.DoctorId.HasValue != VisitTypeResourceRule.RequiresDoctor(visitType))
        {
            throw new AppointmentRequestDomainException("The proposed doctor assignment must match the visit type.");
        }

        if (proposal.Status != ProposalStatus.Pending)
        {
            throw new AppointmentRequestDomainException("Only a pending proposal can be created.");
        }

        if (proposal.IsExpired(DateTimeOffset.UtcNow))
        {
            throw new AppointmentRequestDomainException("The proposal is already expired.");
        }

        Proposal = proposal;
        ProposalDiagnostic = null;
        Status = AppointmentRequestStatus.ProposalSent;
        Touch();
    }

    public void AcceptProposal() => AcceptProposal(DateTimeOffset.UtcNow);

    public void AcceptProposal(DateTimeOffset now)
    {
        EnsureProposalCanBeAnswered();

        if (Proposal!.IsExpired(now))
        {
            throw new AppointmentRequestDomainException("The proposal has expired.");
        }

        Proposal = Proposal.Accept(now);
        Status = AppointmentRequestStatus.Accepted;
        Touch();
    }

    public void RejectProposal(string reason) => RejectProposal(reason, DateTimeOffset.UtcNow);

    public void RejectProposal(string reason, DateTimeOffset now)
    {
        EnsureProposalCanBeAnswered();

        if (Proposal!.IsExpired(now))
        {
            throw new AppointmentRequestDomainException("The proposal has expired.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new AppointmentRequestDomainException("A rejection reason is required.");
        }

        Proposal = Proposal!.Reject(reason);
        Status = AppointmentRequestStatus.Rejected;
        Touch();
    }

    public bool CanRequestAnotherSlot() =>
        (Status == AppointmentRequestStatus.ProposalSent && Proposal?.Status == ProposalStatus.Pending) ||
        (Status == AppointmentRequestStatus.Expired && Proposal?.Status == ProposalStatus.Expired);

    public void RequestAnotherSlot(DateTimeOffset now)
    {
        if (!CanRequestAnotherSlot())
        {
            throw new AppointmentRequestDomainException("There is no proposal for which another slot can be requested.");
        }

        if (AnotherSlotRequestedAt is null)
        {
            AnotherSlotRequestedAt = now;
            Touch();
        }
    }

    public void ExpireProposal()
    {
        EnsureProposalCanBeAnswered();

        if (!Proposal!.IsExpired(DateTimeOffset.UtcNow))
        {
            throw new AppointmentRequestDomainException("The proposal has not expired.");
        }

        Proposal = Proposal.Expire();
        Status = AppointmentRequestStatus.Expired;
        Touch();
    }

    public void Cancel(string reason)
    {
        if (!AppointmentRequestTransitionRule.CanCancel(Status))
        {
            throw new AppointmentRequestDomainException("The request cannot be cancelled in the current state.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new AppointmentRequestDomainException("A cancellation reason is required.");
        }

        var trimmedReason = reason.Trim();
        if (trimmedReason.Length > 500)
        {
            throw new AppointmentRequestDomainException("Cancellation reason cannot exceed 500 characters.");
        }

        Status = AppointmentRequestStatus.Cancelled;
        CancellationReason = trimmedReason;
        Touch();
    }

    private void EnsureProposalCanBeAnswered()
    {
        if (!AppointmentRequestTransitionRule.CanRespondToProposal(Status) ||
            Proposal?.Status != ProposalStatus.Pending || AnotherSlotRequestedAt.HasValue)
        {
            throw new AppointmentRequestDomainException("There is no pending proposal to respond to.");
        }
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
