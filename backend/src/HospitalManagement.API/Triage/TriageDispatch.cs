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
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IAppointmentProposalService>();
            var proposal = await service.GenerateAsync(accountId, triage.RequestId, cancellationToken);
            var level = proposal.Outcome is ProposalGenerationOutcome.ConfigurationInvalid or ProposalGenerationOutcome.ValidationFailed
                ? LogLevel.Warning
                : proposal.Outcome == ProposalGenerationOutcome.PersistenceFailed ? LogLevel.Error : LogLevel.Information;
            logger.Log(level, "Proposal generation for request {RequestId} ended with {Outcome} and reason {ReasonCode}.",
                triage.RequestId, proposal.Outcome, proposal.ReasonCode);

            if (proposal.Outcome is ProposalGenerationOutcome.Created or ProposalGenerationOutcome.Reused)
            {
                return triage with { Status = nameof(AppointmentRequestStatus.ProposalSent), UpdatedAt = proposal.UpdatedAt };
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogInformation("Proposal generation for request {RequestId} ended with reason {ReasonCode}.",
                triage.RequestId, "proposal_canceled");
        }
        catch (Exception)
        {
            logger.LogError("Proposal generation for request {RequestId} ended with reason {ReasonCode}.",
                triage.RequestId, "proposal_execution_failed");
        }

        return triage;
    }
}
