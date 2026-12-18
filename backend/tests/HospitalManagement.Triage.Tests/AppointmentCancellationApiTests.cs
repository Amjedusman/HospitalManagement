using System.Security.Claims;
using HospitalManagement.API.Controllers;
using HospitalManagement.Application.Features.Appointments.DTO.Responses;
using HospitalManagement.Application.Features.Appointments.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace HospitalManagement.Triage.Tests;

public sealed class AppointmentCancellationApiTests
{
    [Theory]
    [InlineData(AppointmentCancellationOutcome.WindowClosed, 409, "appointment_cancellation_window_closed")]
    [InlineData(AppointmentCancellationOutcome.AlreadyCancelled, 409, "appointment_already_cancelled")]
    [InlineData(AppointmentCancellationOutcome.NotConfirmed, 409, "appointment_not_confirmed")]
    [InlineData(AppointmentCancellationOutcome.Changed, 409, "appointment_cancellation_conflict")]
    [InlineData(AppointmentCancellationOutcome.NotFound, 404, null)]
    [InlineData(AppointmentCancellationOutcome.Forbidden, 403, null)]
    public async Task CancellationMapsPatientSafeProblems(AppointmentCancellationOutcome outcome, int status, string? code)
    {
        var service = new CancellationService(outcome);
        var controller = Controller(service, Guid.NewGuid());
        var result = Assert.IsType<ObjectResult>(await controller.Cancel(Guid.NewGuid(), default));
        Assert.Equal(status, result.StatusCode);
        var problem = Assert.IsType<ProblemDetails>(result.Value);
        if (code is not null) Assert.Equal(code, problem.Extensions["code"]);
    }

    [Fact]
    public async Task CancellationUsesAccountClaimAndActualAppointmentId()
    {
        var accountId = Guid.NewGuid();
        var appointmentId = Guid.NewGuid();
        var service = new CancellationService(AppointmentCancellationOutcome.Success);
        var result = Assert.IsType<OkObjectResult>(await Controller(service, accountId).Cancel(appointmentId, default));
        Assert.Equal("Cancelled", Assert.IsType<AppointmentCancellationResponse>(result.Value).Status);
        Assert.Equal((accountId, appointmentId), service.CalledWith);

        var anonymous = Assert.IsType<ObjectResult>(await Controller(service, null).Cancel(Guid.NewGuid(), default));
        Assert.Equal(401, anonymous.StatusCode);
        Assert.Equal((accountId, appointmentId), service.CalledWith);
    }

    [Theory]
    [InlineData(null, false, true)]
    [InlineData("Doctor", false, false)]
    [InlineData("Patient", true, false)]
    public async Task EndpointPolicyChallengesAnonymousAndForbidsOtherRoles(string? role, bool allowed, bool challenged)
    {
        using var services = new ServiceCollection().AddLogging().AddAuthorization().BuildServiceProvider();
        var provider = services.GetRequiredService<IAuthorizationPolicyProvider>();
        var attributes = typeof(AppointmentsController).GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<IAuthorizeData>();
        var policy = Assert.IsType<AuthorizationPolicy>(await AuthorizationPolicy.CombineAsync(provider, attributes));
        var principal = new ClaimsPrincipal(role is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "Fixture"));
        var context = new DefaultHttpContext { User = principal };
        var authentication = role is null
            ? AuthenticateResult.NoResult()
            : AuthenticateResult.Success(new AuthenticationTicket(principal, "Fixture"));

        var evaluator = new PolicyEvaluator(services.GetRequiredService<IAuthorizationService>());
        var result = await evaluator.AuthorizeAsync(policy, authentication, context, context);
        Assert.Equal(allowed, result.Succeeded);
        Assert.Equal(challenged, result.Challenged);
        Assert.Equal(!allowed && !challenged, result.Forbidden);
    }

    private static AppointmentsController Controller(CancellationService service, Guid? accountId)
    {
        var identity = accountId is { } id
            ? new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id.ToString())], "Fixture")
            : new ClaimsIdentity();
        return new AppointmentsController(service)
        {
            ControllerContext = new() { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) } }
        };
    }

    private sealed class CancellationService(AppointmentCancellationOutcome outcome) : IAppointmentCancellationService
    {
        public (Guid AccountId, Guid AppointmentId) CalledWith { get; private set; }

        public Task<AppointmentCancellationResult> CancelAsync(Guid accountId, Guid appointmentId, CancellationToken ct)
        {
            CalledWith = (accountId, appointmentId);
            return Task.FromResult(new AppointmentCancellationResult(outcome,
                outcome == AppointmentCancellationOutcome.Success ? new("Cancelled", DateTimeOffset.UnixEpoch) : null));
        }
    }
}
