using System.Security.Claims;
using HospitalManagement.Application.Features.AppointmentRequests;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Requests;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Application.Features.AppointmentRequests.Interfaces;
using HospitalManagement.Application.Features.Triage.DTO.Responses;
using HospitalManagement.API.Triage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HospitalManagement.API.Controllers;

[ApiController]
[Authorize(Roles = "Patient")]
[Route("api/appointment-requests")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class AppointmentRequestsController(
    IAppointmentRequestService service, TriageDispatch triage, IAppointmentProposalResponseService proposals,
    IWebHostEnvironment? environment = null) : ControllerBase
{
    [HttpPost("{requestId:guid}/proposal/accept")]
    public async Task<IActionResult> AcceptProposal(Guid requestId, CancellationToken cancellationToken) =>
        TryGetAccountId(out var accountId)
            ? ToProposalAction(await proposals.AcceptAsync(accountId, requestId, cancellationToken))
            : Problem(statusCode: StatusCodes.Status401Unauthorized);

    [HttpPost("{requestId:guid}/proposal/reject")]
    public async Task<IActionResult> RejectProposal(Guid requestId, RejectAppointmentProposalRequest input,
        CancellationToken cancellationToken) =>
        TryGetAccountId(out var accountId)
            ? ToProposalAction(await proposals.RejectAsync(accountId, requestId, input.Reason, cancellationToken))
            : Problem(statusCode: StatusCodes.Status401Unauthorized);

    [HttpPost("{requestId:guid}/proposal/request-another-slot")]
    public async Task<IActionResult> RequestAnotherSlot(Guid requestId, CancellationToken cancellationToken) =>
        TryGetAccountId(out var accountId)
            ? ToProposalAction(await proposals.RequestAnotherSlotAsync(accountId, requestId, cancellationToken))
            : Problem(statusCode: StatusCodes.Status401Unauthorized);

    private IActionResult ToProposalAction(ProposalResponseResult result) => result.Outcome switch
    {
        ProposalResponseOutcome.Success => Ok(result.Value),
        ProposalResponseOutcome.Forbidden => Problem(statusCode: StatusCodes.Status403Forbidden),
        ProposalResponseOutcome.NotFound => Problem(statusCode: StatusCodes.Status404NotFound),
        ProposalResponseOutcome.InvalidReason => ValidationProblem(new ValidationProblemDetails(
            new Dictionary<string, string[]> { ["reason"] = ["Enter a rejection reason of 1 to 500 characters."] })
            { Status = StatusCodes.Status400BadRequest }),
        ProposalResponseOutcome.Expired => ProposalProblem(409, "proposal_expired", "This proposal has expired."),
        ProposalResponseOutcome.NotActionable => ProposalProblem(409, "proposal_not_actionable", "This proposal can no longer be answered."),
        ProposalResponseOutcome.InvalidState => ProposalProblem(409, "proposal_invalid_state", "This request cannot accept that response."),
        ProposalResponseOutcome.RejectionMismatch => ProposalProblem(409, "proposal_rejection_mismatch", "This proposal was already rejected with a different reason."),
        ProposalResponseOutcome.SlotUnavailable => ProposalProblem(409, "proposal_slot_unavailable", "The proposed slot is no longer available."),
        ProposalResponseOutcome.OutcomeUnknown => ProposalProblem(503, "confirmation_outcome_unknown", "Confirmation could not be verified. Refresh the request status before trying again."),
        _ => throw new InvalidOperationException("Unexpected proposal response.")
    };

    private ObjectResult ProposalProblem(int status, string code, string message) =>
        Problem(statusCode: status, detail: message, extensions: new Dictionary<string, object?> { ["code"] = code });

    [HttpPost("drafts")]
    public async Task<IActionResult> CreateDraft(AppointmentRequestInput input, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await service.CreateDraftAsync(accountId, input, cancellationToken);
        return ToActionResult(result, created: true);
    }

    [HttpPut("{requestId:guid}/draft")]
    public async Task<IActionResult> UpdateDraft(
        Guid requestId, AppointmentRequestInput input, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await service.UpdateDraftAsync(accountId, requestId, input, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost]
    public async Task<IActionResult> Submit(SubmitAppointmentRequestInput input, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await service.SubmitAsync(accountId, null, input, cancellationToken);
        return ToActionResult(await RunInitialTriageAsync(accountId, result, cancellationToken), created: true);
    }

    [HttpPost("{requestId:guid}/submit")]
    public async Task<IActionResult> SubmitDraft(
        Guid requestId, SubmitAppointmentRequestInput input, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await service.SubmitAsync(accountId, requestId, input, cancellationToken);
        return ToActionResult(await RunInitialTriageAsync(accountId, result, cancellationToken));
    }

    [HttpPost("{requestId:guid}/triage")]
    public async Task<IActionResult> RetryTriage(Guid requestId, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
            return Problem(statusCode: StatusCodes.Status401Unauthorized);

        var result = await triage.ProcessAsync(accountId, requestId, cancellationToken);
        return result.Outcome switch
        {
            TriageResponseOutcome.Forbidden => Problem(statusCode: StatusCodes.Status403Forbidden),
            TriageResponseOutcome.NotFound => Problem(statusCode: StatusCodes.Status404NotFound),
            TriageResponseOutcome.Ineligible => Problem(statusCode: StatusCodes.Status409Conflict,
                detail: "The appointment request is not eligible for triage."),
            _ => Ok(new { result.RequestId, result.Status, result.Message, result.UpdatedAt })
        };
    }

    [HttpGet("me")]
    public async Task<IActionResult> ListMine(CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await service.ListAsync(accountId, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet("{requestId:guid}")]
    public async Task<IActionResult> Get(Guid requestId, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await service.GetAsync(accountId, requestId, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet("{requestId:guid}/status")]
    public async Task<IActionResult> Status(Guid requestId, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await service.GetStatusAsync(accountId, requestId, cancellationToken);
        if (environment?.IsDevelopment() != true && result.Value is { } status)
            result = result with { Value = status with { ProposalDiagnostic = null } };
        return ToActionResult(result);
    }

    [HttpGet("options")]
    public async Task<IActionResult> Options(CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized);
        }

        var result = await service.GetOptionsAsync(accountId, cancellationToken);
        return ToActionResult(result);
    }

    [HttpGet("options/doctors")]
    public async Task<IActionResult> DoctorOptions(
        [FromQuery] Guid? facilityId, [FromQuery] string? department, CancellationToken cancellationToken)
    {
        if (!TryGetAccountId(out var accountId))
            return Problem(statusCode: StatusCodes.Status401Unauthorized);

        return ToActionResult(await service.GetDoctorOptionsAsync(accountId, facilityId, department, cancellationToken));
    }

    [HttpGet("catalogues")]
    public async Task<IActionResult> Catalogues(
        [FromQuery] string? category, [FromQuery(Name = "q")] string? search, CancellationToken cancellationToken,
        [FromQuery] int page = 1)
    {
        if (!TryGetAccountId(out var accountId))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized);
        }

        return ToActionResult(await service.SearchCatalogueAsync(accountId, category, search, page, cancellationToken));
    }

    private bool TryGetAccountId(out Guid accountId) =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out accountId) && accountId != Guid.Empty;

    private async Task<AppointmentRequestResult<AppointmentRequestWriteResponse>> RunInitialTriageAsync(
        Guid accountId, AppointmentRequestResult<AppointmentRequestWriteResponse> submission,
        CancellationToken cancellationToken)
    {
        if (submission.Value is not { } saved || submission.Outcome != AppointmentRequestOutcome.Success)
            return submission;

        var result = await triage.AfterSubmissionAsync(accountId, saved.RequestId, cancellationToken);
        return result is { Outcome: TriageResponseOutcome.Current, Status: { } status }
            ? submission with
            {
                Value = saved with { Status = status, UpdatedAt = result.UpdatedAt ?? saved.UpdatedAt, TriageMessage = result.Message }
            }
            : submission;
    }

    private IActionResult ToActionResult<T>(AppointmentRequestResult<T> result, bool created = false)
        where T : class
    {
        return result.Outcome switch
        {
            AppointmentRequestOutcome.Success when created && result.Value is AppointmentRequestWriteResponse details =>
                CreatedAtAction(nameof(Get), new { requestId = details.RequestId }, details),
            AppointmentRequestOutcome.Success => Ok(result.Value),
            AppointmentRequestOutcome.Forbidden => Problem(statusCode: StatusCodes.Status403Forbidden),
            AppointmentRequestOutcome.NotFound => Problem(statusCode: StatusCodes.Status404NotFound),
            AppointmentRequestOutcome.Conflict => Problem(statusCode: StatusCodes.Status409Conflict,
                detail: "Only a draft appointment request can be edited or submitted."),
            AppointmentRequestOutcome.Invalid => ValidationProblem(
                new ValidationProblemDetails(result.Errors!.ToDictionary(entry => entry.Key, entry => entry.Value))
                { Status = StatusCodes.Status400BadRequest }),
            AppointmentRequestOutcome.Disabled => Problem(
                detail: "Online appointment requests are disabled.", instance: null,
                statusCode: StatusCodes.Status403Forbidden, title: null, type: null,
                extensions: new Dictionary<string, object?> { ["code"] = "appointment_requests_disabled" }),
            AppointmentRequestOutcome.SettingsUnavailable => Problem(
                detail: "Appointment request settings are unavailable. Try again later.", instance: null,
                statusCode: StatusCodes.Status503ServiceUnavailable, title: null, type: null,
                extensions: new Dictionary<string, object?> { ["code"] = "appointment_request_settings_unavailable" }),
            _ => throw new InvalidOperationException("Unexpected appointment request outcome.")
        };
    }
}
