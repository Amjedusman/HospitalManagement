using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Application.Features.AppointmentRequests.Interfaces;
using HospitalManagement.Application.Features.Triage.DTO.Responses;
using HospitalManagement.Application.Features.Triage.Interfaces;
using HospitalManagement.Domain.AppointmentRequests.Enums;

namespace HospitalManagement.API.Triage;

public sealed class TriageDispatch(
    IServiceScopeFactory scopes, IHostApplicationLifetime lifetime, ILogger<TriageDispatch> logger)
{
    public async Task<TriageResponse?> AfterSubmissionAsync(
        Guid accountId, Guid requestId, CancellationToken callerCancellation)
    {
        try
        {
            return await ProcessAsync(accountId, requestId, callerCancellation);
        }
        catch (OperationCanceledException) when (callerCancellation.IsCancellationRequested ||
                                                  lifetime.ApplicationStopping.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception)
        {
            logger.LogError("Initial triage failed after appointment submission committed.");
            return null;
        }
    }

    public async Task<TriageResponse> ProcessAsync(Guid accountId, Guid requestId, CancellationToken callerCancellation)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            callerCancellation, lifetime.ApplicationStopping);
        TriageResponse result;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IProcessTriageService>();
            result = await service.ProcessAsync(accountId, requestId, cancellation.Token);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            logger.LogInformation("Triage was interrupted by {CancellationSource}.",
                lifetime.ApplicationStopping.IsCancellationRequested ? "application shutdown" : "caller cancellation");
            throw;
        }

        if (result.Outcome != TriageResponseOutcome.Current ||
            result.Status is not (nameof(AppointmentRequestStatus.Triaged) or nameof(AppointmentRequestStatus.ProposalSent)))
        {
            return result;
        }

        return await GenerateProposalAsync(accountId, result, cancellation.Token);
    }

    private async Task<TriageResponse> GenerateProposalAsync(
        Guid accountId, TriageResponse triage, CancellationToken cancellationToken)
    {
        var attempt = Guid.NewGuid();
        var interrupted = false;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(lifetime.ApplicationStopping);
        deadline.CancelAfter(TimeSpan.FromSeconds(45));
        try
        {
            await using (var setup = scopes.CreateAsyncScope())
            {
                await setup.ServiceProvider.GetRequiredService<IAppointmentProposalService>()
                    .BeginAttemptAsync(accountId, triage.RequestId, attempt, deadline.Token);
            }

            await using var scope = scopes.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IAppointmentProposalService>();
            var proposal = await service.GenerateAsync(accountId, triage.RequestId, deadline.Token, attempt);
            interrupted = proposal.Outcome is ProposalGenerationOutcome.Canceled or ProposalGenerationOutcome.Contended
                or ProposalGenerationOutcome.PersistenceFailed or ProposalGenerationOutcome.ValidationFailed;
            var level = proposal.Outcome is ProposalGenerationOutcome.ConfigurationInvalid or ProposalGenerationOutcome.ValidationFailed
                ? LogLevel.Warning
                : proposal.Outcome == ProposalGenerationOutcome.PersistenceFailed ? LogLevel.Error : LogLevel.Information;
            logger.Log(level, "Proposal generation for request {RequestId} ended with {Outcome} and reason {ReasonCode}.",
                triage.RequestId, proposal.Outcome, proposal.ReasonCode);

            if (proposal.Outcome == ProposalGenerationOutcome.Referred)
                return triage with { Status = nameof(AppointmentRequestStatus.Referred), UpdatedAt = proposal.UpdatedAt };

            if (proposal.Outcome is ProposalGenerationOutcome.Created or ProposalGenerationOutcome.Reused)
            {
                return triage with { Status = nameof(AppointmentRequestStatus.ProposalSent), UpdatedAt = proposal.UpdatedAt };
            }
        }
        catch (OperationCanceledException) when (deadline.IsCancellationRequested || cancellationToken.IsCancellationRequested)
        {
            interrupted = true;
            logger.LogInformation("Proposal generation for request {RequestId} ended with reason {ReasonCode}.",
                triage.RequestId, "proposal_canceled");
        }
        catch (Exception exception)
        {
            interrupted = true;
            logger.LogError(exception, "Proposal generation for request {RequestId} ended with reason {ReasonCode}.",
                triage.RequestId, "proposal_execution_failed");
        }

        if (interrupted)
        {
            try
            {
                using var recovery = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                await using var scope = scopes.CreateAsyncScope();
                if (await scope.ServiceProvider.GetRequiredService<IAppointmentProposalService>()
                    .EndInterruptedAttemptAsync(accountId, triage.RequestId, attempt, recovery.Token))
                    return triage with { Status = nameof(AppointmentRequestStatus.Referred) };
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Could not persist the scheduling outcome for request {RequestId}.", triage.RequestId);
            }
        }

        return triage;
    }
}
