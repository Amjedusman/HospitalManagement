using System.Security.Claims;
using HospitalManagement.Application.Features.Appointments.DTO.Responses;
using HospitalManagement.Application.Features.Appointments.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HospitalManagement.API.Controllers;

[ApiController]
[Authorize(Roles = "Patient")]
[Route("api/appointments")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AppointmentsController(IAppointmentCancellationService cancellationService) : ControllerBase
{
    [HttpPost("{appointmentId:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid appointmentId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var accountId) || accountId == Guid.Empty)
            return Problem(statusCode: StatusCodes.Status401Unauthorized);

        var result = await cancellationService.CancelAsync(accountId, appointmentId, cancellationToken);
        return result.Outcome switch
        {
            AppointmentCancellationOutcome.Success => Ok(result.Value),
            AppointmentCancellationOutcome.Forbidden => Problem(statusCode: StatusCodes.Status403Forbidden),
            AppointmentCancellationOutcome.NotFound => Problem(statusCode: StatusCodes.Status404NotFound),
            AppointmentCancellationOutcome.NotConfirmed => CancellationConflict(
                "appointment_not_confirmed", "Only confirmed appointments can be cancelled."),
            AppointmentCancellationOutcome.AlreadyCancelled => CancellationConflict(
                "appointment_already_cancelled", "This appointment is already cancelled."),
            AppointmentCancellationOutcome.WindowClosed => CancellationConflict(
                "appointment_cancellation_window_closed", "The 24-hour cancellation window has closed."),
            AppointmentCancellationOutcome.Changed => CancellationConflict(
                "appointment_cancellation_conflict", "The appointment changed. Refresh its status and try again."),
            _ => throw new InvalidOperationException("Unexpected appointment cancellation result.")
        };
    }

    private ObjectResult CancellationConflict(string code, string detail) =>
        Problem(statusCode: StatusCodes.Status409Conflict, detail: detail,
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
