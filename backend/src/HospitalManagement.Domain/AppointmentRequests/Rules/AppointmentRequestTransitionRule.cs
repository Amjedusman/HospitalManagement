using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.Triage.Enums;
using HospitalManagement.Domain.Triage.Rules;

namespace HospitalManagement.Domain.AppointmentRequests.Rules;

public static class AppointmentRequestTransitionRule
{
    public static bool CanEditDraft(AppointmentRequestStatus status) =>
        status == AppointmentRequestStatus.Draft;

    public static bool CanSubmit(AppointmentRequestStatus status) =>
        status == AppointmentRequestStatus.Draft;

    public static bool CanCancel(AppointmentRequestStatus status) =>
        status is AppointmentRequestStatus.Draft
            or AppointmentRequestStatus.Submitted
            or AppointmentRequestStatus.UnderValidation
            or AppointmentRequestStatus.AwaitingTriage
            or AppointmentRequestStatus.PendingManualTriage
            or AppointmentRequestStatus.Triaged
            or AppointmentRequestStatus.Referred
            or AppointmentRequestStatus.ProposalSent;

    public static bool CanCreateProposal(AppointmentRequestStatus status, TriageDecision? decision) =>
        status == AppointmentRequestStatus.Triaged &&
        decision is { } value && TriageDecisionPolicy.CanProceedToProposal(value);

    public static bool CanRespondToProposal(AppointmentRequestStatus status) =>
        status == AppointmentRequestStatus.ProposalSent;

    public static bool IsTerminal(AppointmentRequestStatus status) =>
        status is AppointmentRequestStatus.ValidationFailed
            or AppointmentRequestStatus.Accepted
            or AppointmentRequestStatus.Rejected
            or AppointmentRequestStatus.Cancelled
            or AppointmentRequestStatus.Expired;
}
