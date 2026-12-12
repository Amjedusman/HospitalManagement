namespace HospitalManagement.Domain.AppointmentRequests.Enums;

public enum AppointmentRequestStatus
{
    Draft,
    Submitted,
    UnderValidation,
    ValidationFailed,
    AwaitingTriage,
    PendingManualTriage,
    Triaged,
    Referred,
    ProposalSent,
    Accepted,
    Rejected,
    Cancelled,
    Expired
}
