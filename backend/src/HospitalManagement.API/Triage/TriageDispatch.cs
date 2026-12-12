using HospitalManagement.Application.Features.Triage.DTO.Responses;
using HospitalManagement.Application.Features.Triage.Interfaces;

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
        await using var scope = scopes.CreateAsyncScope();
        try
        {
            var service = scope.ServiceProvider.GetRequiredService<IProcessTriageService>();
            return await service.ProcessAsync(accountId, requestId, cancellation.Token);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            logger.LogInformation("Triage was interrupted by {CancellationSource}.",
                lifetime.ApplicationStopping.IsCancellationRequested ? "application shutdown" : "caller cancellation");
            throw;
        }
    }
}
