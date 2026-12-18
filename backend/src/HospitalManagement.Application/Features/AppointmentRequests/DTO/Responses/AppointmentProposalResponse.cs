namespace HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;

public enum ProposalResponseOutcome
{
    Success, Forbidden, NotFound, InvalidReason, Expired, NotActionable,
    InvalidState, SlotUnavailable, RejectionMismatch, OutcomeUnknown, Contended
}

public sealed record AppointmentProposalResponse(
    Guid RequestId, string Status, DateTimeOffset? AnotherSlotRequestedAt,
    string? RejectionReason = null, Guid? AppointmentId = null, DateTimeOffset? ConfirmedAt = null);

public sealed record ProposalResponseResult(ProposalResponseOutcome Outcome, AppointmentProposalResponse? Value = null);

public sealed record ProposalSlotSummary(
    string Facility, string Doctor, string? Nurse, string? Room, string? FacilityTimeZone,
    DateTimeOffset Start, DateTimeOffset End);

public sealed record PatientProposalSummary(
    ProposalSlotSummary Slot, string Status, DateTimeOffset ExpiresAt,
    bool CanAccept, bool CanReject, bool CanRequestAnotherSlot, string? RejectionReason);

public sealed record PatientAppointmentSummary(
    Guid AppointmentId, DateTimeOffset? ConfirmedAt, ProposalSlotSummary Slot, string Status,
    DateTimeOffset? CancelledAt, DateTimeOffset CancellationCutoff, bool CanCancel);
