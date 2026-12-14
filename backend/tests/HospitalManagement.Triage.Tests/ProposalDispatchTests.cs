using HospitalManagement.API.Triage;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Application.Features.AppointmentRequests.Interfaces;
using HospitalManagement.Application.Features.Triage.DTO.Responses;
using HospitalManagement.Application.Features.Triage.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace HospitalManagement.Triage.Tests;

public sealed class ProposalDispatchTests
{
    [Fact]
    public async Task ProposalFailurePreservesTriageAndRetryUsesAnotherProposalScope()
    {
        var state = new DispatchState("Triaged");
        await using var provider = CreateServices(state);
        var dispatch = new TriageDispatch(provider.GetRequiredService<IServiceScopeFactory>(),
            new HostLifetime(), NullLogger<TriageDispatch>.Instance);
        var account = Guid.NewGuid();
        var request = Guid.NewGuid();

        var first = await dispatch.AfterSubmissionAsync(account, request, CancellationToken.None);
        var retry = await dispatch.ProcessAsync(account, request, CancellationToken.None);

        Assert.Equal("Triaged", first!.Status);
        Assert.Equal("ProposalSent", retry.Status);
        Assert.Equal(2, state.TriageScopesDisposed);
        Assert.Equal(5, state.ProposalScopesDisposed);
        Assert.Equal(new[] { true, true }, state.TriageWasDisposedBeforeProposal);
        Assert.All(state.Calls, call => Assert.Equal((account, request), call));
    }

    [Theory]
    [InlineData("Referred")]
    [InlineData("AwaitingTriage")]
    [InlineData("PendingManualTriage")]
    public async Task OtherTriageOutcomesNeverDispatchProposalGeneration(string status)
    {
        var state = new DispatchState(status);
        await using var provider = CreateServices(state);
        var dispatch = new TriageDispatch(provider.GetRequiredService<IServiceScopeFactory>(),
            new HostLifetime(), NullLogger<TriageDispatch>.Instance);

        Assert.Equal(status, (await dispatch.ProcessAsync(Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None)).Status);
        Assert.Empty(state.TriageWasDisposedBeforeProposal);
    }

    private static ServiceProvider CreateServices(DispatchState state) =>
        new ServiceCollection()
            .AddScoped<IProcessTriageService>(_ => new TriageStub(state))
            .AddScoped<IAppointmentProposalService>(_ => new ProposalStub(state))
            .BuildServiceProvider();

    private sealed class DispatchState(string status)
    {
        public string Status { get; } = status;
        public int TriageScopesDisposed { get; set; }
        public int ProposalScopesDisposed { get; set; }
        public List<bool> TriageWasDisposedBeforeProposal { get; } = [];
        public List<(Guid Account, Guid Request)> Calls { get; } = [];
    }

    private sealed class TriageStub(DispatchState state) : IProcessTriageService, IDisposable
    {
        public Task<TriageResponse> ProcessAsync(Guid accountId, Guid requestId, CancellationToken cancellationToken)
        {
            state.Calls.Add((accountId, requestId));
            return Task.FromResult(new TriageResponse(TriageResponseOutcome.Current, requestId, state.Status));
        }

        public void Dispose() => state.TriageScopesDisposed++;
    }

    private sealed class ProposalStub(DispatchState state) : IAppointmentProposalService, IDisposable
    {
        public Task BeginAttemptAsync(Guid accountId, Guid requestId, Guid attemptId, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task<bool> EndInterruptedAttemptAsync(Guid accountId, Guid requestId, Guid attemptId, CancellationToken cancellationToken) =>
            Task.FromResult(false);

        public Task<AppointmentProposalGenerationResult> GenerateAsync(
            Guid accountId, Guid requestId, CancellationToken cancellationToken, Guid? attemptId = null)
        {
            state.Calls.Add((accountId, requestId));
            state.TriageWasDisposedBeforeProposal.Add(state.TriageScopesDisposed > state.TriageWasDisposedBeforeProposal.Count);
            if (state.TriageWasDisposedBeforeProposal.Count == 1)
            {
                throw new InvalidOperationException("Fixture failure");
            }

            return Task.FromResult(new AppointmentProposalGenerationResult(
                ProposalGenerationOutcome.Created, "proposal_created", DateTimeOffset.UtcNow));
        }

        public void Dispose() => state.ProposalScopesDisposed++;
    }

    private sealed class HostLifetime : IHostApplicationLifetime
    {
        public CancellationToken ApplicationStarted => CancellationToken.None;
        public CancellationToken ApplicationStopping => CancellationToken.None;
        public CancellationToken ApplicationStopped => CancellationToken.None;
        public void StopApplication() { }
    }
}
