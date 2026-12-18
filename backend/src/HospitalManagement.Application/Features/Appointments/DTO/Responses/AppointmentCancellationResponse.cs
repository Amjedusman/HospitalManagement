namespace HospitalManagement.Application.Features.Appointments.DTO.Responses;

public enum AppointmentCancellationOutcome
{
    Success, Forbidden, NotFound, NotConfirmed, AlreadyCancelled, WindowClosed, Changed
}

public sealed record AppointmentCancellationResponse(string Status, DateTimeOffset CancelledAt);

public sealed record AppointmentCancellationResult(
    AppointmentCancellationOutcome Outcome, AppointmentCancellationResponse? Value = null);
