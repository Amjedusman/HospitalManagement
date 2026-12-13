using System.Security.Claims;
using HospitalManagement.API.Controllers;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Application.Features.AppointmentRequests.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace HospitalManagement.Triage.Tests;

public sealed class ProposalResponseApiTests
{
    [Theory]
    [InlineData(ProposalResponseOutcome.Expired, 409, "proposal_expired")]
    [InlineData(ProposalResponseOutcome.InvalidState, 409, "proposal_invalid_state")]
    [InlineData(ProposalResponseOutcome.SlotUnavailable, 409, "proposal_slot_unavailable")]
    [InlineData(ProposalResponseOutcome.OutcomeUnknown, 503, "confirmation_outcome_unknown")]
    [InlineData(ProposalResponseOutcome.NotFound, 404, null)]
    [InlineData(ProposalResponseOutcome.Forbidden, 403, null)]
    public async Task AcceptMapsApplicationOutcomeToPatientSafeProblem(ProposalResponseOutcome outcome, int status, string? code)
    {
        var controller = Controller(outcome, Guid.NewGuid());
        var result = Assert.IsType<ObjectResult>(await controller.AcceptProposal(Guid.NewGuid(), default));
        Assert.Equal(status, result.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(result.Value);
        if (code is not null) Assert.Equal(code, problem.Extensions["code"]);
    }

    [Fact]
    public async Task MissingAccountClaimCannotInvokeProposalService()
    {
        var controller = Controller(ProposalResponseOutcome.Success, null);
        var result = Assert.IsType<ObjectResult>(await controller.AcceptProposal(Guid.NewGuid(), default));
        Assert.Equal(401, result.StatusCode);
        var policy = Assert.Single(typeof(AppointmentRequestsController).GetCustomAttributes(typeof(AuthorizeAttribute), true));
        Assert.Equal("Patient", ((AuthorizeAttribute)policy).Roles);
    }

    private static AppointmentRequestsController Controller(ProposalResponseOutcome outcome, Guid? account)
    {
        var principal = new ClaimsPrincipal(account is { } id
            ? new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id.ToString())], "Fixture")
            : new ClaimsIdentity());
        return new AppointmentRequestsController(null!, null!, new ProposalService(outcome))
            { ControllerContext = new() { HttpContext = new DefaultHttpContext { User = principal } } };
    }

    private sealed class ProposalService(ProposalResponseOutcome outcome) : IAppointmentProposalResponseService
    {
        public Task<ProposalResponseResult> AcceptAsync(Guid accountId, Guid requestId, CancellationToken ct) =>
            Task.FromResult(new ProposalResponseResult(outcome));
        public Task<ProposalResponseResult> RejectAsync(Guid accountId, Guid requestId, string? reason, CancellationToken ct) =>
            throw new NotSupportedException();
        public Task<ProposalResponseResult> RequestAnotherSlotAsync(Guid accountId, Guid requestId, CancellationToken ct) =>
            throw new NotSupportedException();
    }
}
