using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Domain.AppointmentRequests.Aggregates;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.Triage.Aggregates;
using HospitalManagement.Domain.Triage.Entities;
using HospitalManagement.Domain.Triage.Enums;
using HospitalManagement.Domain.Triage.Rules;
using HospitalManagement.Domain.Triage.ValueObjects;

namespace HospitalManagement.Application.Features.Triage.Services;

internal static class PatientTriageStatus
{
    internal const string EmergencyMatchReason = "emergency_catalogue_match";
    internal const string ScoreDecisionReason = "score_policy_applied";
    private const string ReferralMessage = "A member of staff will contact you.";

    internal static TriageDecisionHistory? LatestEntry(TriageAssessment? assessment) =>
        assessment?.DecisionHistory.MaxBy(entry => entry.Sequence);

    internal static AppointmentRequestStatusResponse ToResponse(
        AppointmentRequest request, TriageAssessment? assessment, bool triageEnabled, DateTimeOffset now,
        bool hasConfirmedAppointment = false)
    {
        var (outcome, message, guidance, band) = Describe(request.Status, LatestEntry(assessment));
        var stage = request.Status switch
        {
            AppointmentRequestStatus.Submitted or AppointmentRequestStatus.UnderValidation => "Submitted",
            AppointmentRequestStatus.AwaitingTriage => triageEnabled ? "UnderTriage" : "Submitted",
            AppointmentRequestStatus.PendingManualTriage => "Pending",
            AppointmentRequestStatus.Accepted when hasConfirmedAppointment => "AppointmentConfirmed",
            AppointmentRequestStatus.ProposalSent when request.Proposal is { Status: ProposalStatus.Pending } proposal &&
                !proposal.IsExpired(now) => "AppointmentProposalAvailable",
            _ => null
        };
        return new(request.Id, request.Status.ToString(), request.CreatedAt, request.UpdatedAt, request.SubmittedAt,
            message, outcome, guidance, band?.ToString(), stage);
    }

    internal static (string? Outcome, string? Message, string? Guidance, UrgencyBand? Band) Describe(
        AppointmentRequestStatus status, TriageDecisionHistory? latest)
    {
        if (status == AppointmentRequestStatus.Referred ||
            (status == AppointmentRequestStatus.ProposalSent && latest?.Attempt?.Band == UrgencyBand.Emergency))
        {
            if (latest is
                {
                    Decision: TriageDecision.ReferToClinicalStaff,
                    Attempt:
                    {
                        Outcome: TriageAttemptOutcome.Decided,
                        InferenceStatus: TriageInferenceStatus.NotAttempted,
                        EmergencyMatched: true,
                        MatchedRules: { Count: > 0 },
                        Band: UrgencyBand.Emergency,
                        Reason: EmergencyMatchReason,
                        PolicyId: TriageDecisionPolicy.Id
                    } emergency
                } &&
                !string.IsNullOrWhiteSpace(emergency.PolicyVersion) &&
                !string.IsNullOrWhiteSpace(emergency.EmergencyPolicyVersion))
                return ("EmergencyReferral", ReferralMessage, ApprovedGuidance(emergency), UrgencyBand.Emergency);

            return (nameof(TriageDecision.ReferToClinicalStaff), ReferralMessage, null, ScoreBand(AppointmentRequestStatus.Referred, latest));
        }

        return status switch
        {
            AppointmentRequestStatus.PendingManualTriage or AppointmentRequestStatus.AwaitingTriage =>
                (null, "Your request is still being processed.", null, null),
            AppointmentRequestStatus.Triaged or AppointmentRequestStatus.ProposalSent when ScoreBand(status, latest) is { } band =>
                (TriageDecisionPolicy.DecisionForBand(band).ToString(), "Your appointment request has been processed.", null, band),
            AppointmentRequestStatus.Triaged => (null, "Your appointment request has been processed.", null, null),
            _ => (null, null, null, null)
        };
    }

    private static string? ApprovedGuidance(TriageAttempt emergency)
    {
        // Older attempts may have stored the shipped development fixture's text.
        var shippedFixture = emergency.MappingVersion == "fixture-1" &&
            emergency.EmergencyPolicyVersion == "fixture-1" &&
            emergency.ModelCompatibilityEvidence == "SyntheticPython stub fixture-1";
        return shippedFixture || string.IsNullOrWhiteSpace(emergency.EmergencyGuidance)
            ? null
            : emergency.EmergencyGuidance;
    }

    private static UrgencyBand? ScoreBand(AppointmentRequestStatus status, TriageDecisionHistory? latest)
    {
        if (latest is not
            {
                Decision: { } decision,
                Attempt:
                {
                    Outcome: TriageAttemptOutcome.Decided,
                    InferenceStatus: TriageInferenceStatus.Success,
                    EmergencyMatched: false,
                    Reason: ScoreDecisionReason,
                    PolicyId: TriageDecisionPolicy.Id,
                    PolicyVersion: TriageDecisionPolicy.Version,
                    Band: { } band
                }
            } ||
            !Enum.IsDefined(band) || TriageDecisionPolicy.DecisionForBand(band) != decision)
            return null;

        var expectedStatus = TriageDecisionPolicy.RequiresClinicalReferral(decision)
            ? AppointmentRequestStatus.Referred
            : AppointmentRequestStatus.Triaged;
        return status == expectedStatus ||
            (band == UrgencyBand.Urgent && status is (AppointmentRequestStatus.Triaged or AppointmentRequestStatus.ProposalSent)) ||
            (expectedStatus == AppointmentRequestStatus.Triaged && status == AppointmentRequestStatus.ProposalSent)
            ? band : null;
    }
}
