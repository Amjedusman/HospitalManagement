using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Application.Features.AppointmentRequests.Interfaces;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Domain.Appointments.Aggregates;
using HospitalManagement.Domain.Appointments.Enums;
using HospitalManagement.Domain.Notifications.Enums;
using HospitalManagement.Domain.Notifications.Aggregates;
using HospitalManagement.Domain.Triage.Enums;
using HospitalManagement.Infrastructure.Persistence.Context;
using HospitalManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HospitalManagement.Scheduling.Tests;

public sealed partial class PostgresSchedulingTests
{
    [PostgresFact]
    public async Task ConcurrentAcceptsCommitOneConfirmationAndAcknowledgement()
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy());
        var id = await CreateResponseFixtureAsync(fixture);
        var owner = fixture.Patients[0].UserAccountId;
        var pair = await Task.WhenAll(AcceptAsync(fixture, owner, id), AcceptAsync(fixture, owner, id));
        Assert.All(pair, result => Assert.Equal(ProposalResponseOutcome.Success, result.Outcome));
        Assert.Equal(pair[0].Value, pair[1].Value);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var appointment = await db.Appointments.SingleAsync(item => item.AppointmentRequestId == id);
        Assert.Equal(AppointmentStatus.Confirmed, appointment.Status);
        Assert.Equal(pair[0].Value!.AppointmentId, appointment.Id);
        Assert.NotNull(appointment.NurseId);
        Assert.NotNull(appointment.RoomId);
        var notice = await db.Notifications.SingleAsync(item => item.RecipientUserAccountId == owner);
        Assert.Equal(NotificationStatus.Sent, notice.Status);
        Assert.Equal(NotificationChannel.InApp, notice.Channel);
        Assert.Contains(appointment.Id.ToString(), notice.Body);
        var request = await db.AppointmentRequests.SingleAsync(item => item.Id == id);
        Assert.Equal(AppointmentRequestStatus.Accepted, request.Status);
        Assert.Equal(ProposalStatus.Accepted, request.Proposal!.Status);
        var recovered = await scope.ServiceProvider.GetRequiredService<IAppointmentConfirmationRepository>()
            .RecoverConfirmationAsync(request.PatientId, id, CancellationToken.None);
        Assert.Equal(pair[0].Value, recovered);
    }

    [PostgresFact]
    public async Task RejectionReplayKeepsOriginalReasonAndCannotBeAccepted()
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy());
        var id = await CreateResponseFixtureAsync(fixture);
        var owner = fixture.Patients[0].UserAccountId;
        await using var scope = fixture.Services.CreateAsyncScope();
        var response = scope.ServiceProvider.GetRequiredService<IAppointmentProposalResponseService>();
        var rejected = await response.RejectAsync(owner, id, "  Cannot attend  ", CancellationToken.None);
        var repeat = await response.RejectAsync(owner, id, "Cannot attend", CancellationToken.None);
        Assert.Equal(ProposalResponseOutcome.Success, rejected.Outcome);
        Assert.Equal(rejected, repeat);
        Assert.Equal("Cannot attend", repeat.Value!.RejectionReason);
        Assert.Equal(ProposalResponseOutcome.RejectionMismatch,
            (await response.RejectAsync(owner, id, "Different reason", CancellationToken.None)).Outcome);
        Assert.Equal(ProposalResponseOutcome.InvalidState, (await AcceptAsync(fixture, owner, id)).Outcome);
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        Assert.False(await db.Appointments.AnyAsync(item => item.AppointmentRequestId == id));
        Assert.False(await db.Notifications.AnyAsync(item => item.RecipientUserAccountId == owner));
    }

    [PostgresFact]
    public async Task StaleProposalCannotBookAndAnotherSlotKeepsOriginalOffer()
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy());
        var id = await CreateResponseFixtureAsync(fixture);
        var owner = fixture.Patients[0].UserAccountId;
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var offer = (await db.AppointmentRequests.AsNoTracking().SingleAsync(item => item.Id == id)).Proposal!;
        var competitor = new Appointment(fixture.Patients[1].Id, offer.DoctorId, offer.FacilityId,
            offer.RoomId, new(offer.Start, offer.End), "Competing fixture", VisitType.Consultation, nurseId: offer.NurseId);
        Assert.True((await TryReserveAsync(fixture, competitor, CancellationToken.None)).IsSchedulable);

        Assert.Equal(ProposalResponseOutcome.NotFound,
            (await AcceptAsync(fixture, fixture.Patients[1].UserAccountId, id)).Outcome);
        Assert.Equal(ProposalResponseOutcome.SlotUnavailable, (await AcceptAsync(fixture, owner, id)).Outcome);
        var response = scope.ServiceProvider.GetRequiredService<IAppointmentProposalResponseService>();
        var recorded = await response.RequestAnotherSlotAsync(owner, id, CancellationToken.None);
        var replay = await response.RequestAnotherSlotAsync(owner, id, CancellationToken.None);
        Assert.Equal(ProposalResponseOutcome.Success, recorded.Outcome);
        Assert.NotNull(recorded.Value!.AnotherSlotRequestedAt);
        Assert.Equal(recorded, replay);
        Assert.Equal(offer, (await db.AppointmentRequests.AsNoTracking().SingleAsync(item => item.Id == id)).Proposal);
        Assert.Equal(ProposalResponseOutcome.NotActionable, (await AcceptAsync(fixture, owner, id)).Outcome);
        Assert.False(await db.Appointments.AnyAsync(item => item.AppointmentRequestId == id));
        Assert.False(await db.Notifications.AnyAsync(item => item.RecipientUserAccountId == owner));
    }

    private static async Task<Guid> CreateResponseFixtureAsync(Fixture fixture)
    {
        var id = await SeedFinalTriageAsync(fixture, TriageDecision.Routine, UrgencyBand.Routine);
        Assert.Equal(ProposalGenerationOutcome.Created,
            (await GenerateAsync(fixture, fixture.Patients[0].UserAccountId, id)).Outcome);
        return id;
    }

    [PostgresFact]
    public Task ConfirmationProtectsDoctorAcrossRequests() => VerifySharedResourceAsync("doctor");

    [PostgresFact]
    public Task ConfirmationProtectsNurseAcrossRequests() => VerifySharedResourceAsync("nurse");

    [PostgresFact]
    public Task ConfirmationProtectsRoomAcrossRequests() => VerifySharedResourceAsync("room");

    [PostgresFact]
    public Task ConfirmationProtectsPatientAcrossRequests() => VerifySharedResourceAsync("patient");

    [PostgresFact]
    public Task AcceptanceAndRejectionSerialize() => VerifyCompetingResponsesAsync(requestAnotherSlot: false);

    [PostgresFact]
    public Task AcceptanceAndAnotherSlotSerialize() => VerifyCompetingResponsesAsync(requestAnotherSlot: true);

    [PostgresFact]
    public async Task NotificationFailureRollsBackStagedConfirmation()
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy(), configure:
            services => services.AddScoped<INotificationRepository, FailingNotificationRepository>());
        var requestId = await CreateResponseFixtureAsync(fixture);
        var owner = fixture.Patients[0].UserAccountId;
        var failure = await Assert.ThrowsAsync<InvalidOperationException>(() => AcceptAsync(fixture, owner, requestId));
        Assert.Equal("Fixture notification failure.", failure.Message);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        Assert.False(await db.Appointments.AnyAsync(item => item.AppointmentRequestId == requestId));
        Assert.False(await db.Notifications.AnyAsync(item => item.RecipientUserAccountId == owner));
        Assert.False(await db.Availability.AnyAsync(item => item.FacilityId == fixture.Facility.Id && item.BookedAppointmentId != null));
        Assert.Equal(AppointmentRequestStatus.ProposalSent,
            (await db.AppointmentRequests.SingleAsync(item => item.Id == requestId)).Status);
    }

    [PostgresFact]
    public async Task LostCommitResponseRecoversThePersistedConfirmation()
    {
        var fault = new CommitFault();
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy(), configure:
            services => services.AddScoped<IUnitOfWork>(provider =>
                new CommitFaultUnitOfWork(new UnitOfWork(provider.GetRequiredService<HospitalManagementDbContext>()), fault)));
        var id = await CreateResponseFixtureAsync(fixture);
        var owner = fixture.Patients[0].UserAccountId;
        fault.Enabled = true;
        var recovered = await AcceptAsync(fixture, owner, id);
        Assert.True(fault.Triggered);
        Assert.Equal(ProposalResponseOutcome.Success, recovered.Outcome);
        Assert.Equal(recovered, await AcceptAsync(fixture, owner, id));
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        Assert.Equal(1, await db.Notifications.CountAsync(item => item.RecipientUserAccountId == owner));
    }

    private static async Task VerifySharedResourceAsync(string shared)
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy());
        var secondPatient = shared == "patient" ? 0 : 1;
        var first = await SeedFinalTriageAsync(fixture, TriageDecision.Routine, UrgencyBand.Routine);
        var second = await SeedFinalTriageAsync(fixture, TriageDecision.Routine, UrgencyBand.Routine, patientIndex: secondPatient);
        await using (var scope = fixture.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
            var firstRequest = await db.AppointmentRequests.SingleAsync(item => item.Id == first);
            var secondRequest = await db.AppointmentRequests.SingleAsync(item => item.Id == second);
            firstRequest.CreateProposal(Offer(fixture, 0, 0, 0));
            secondRequest.CreateProposal(Offer(fixture, shared == "doctor" ? 0 : 1,
                shared == "nurse" ? 0 : 1, shared == "room" ? 0 : 1));
            await db.SaveChangesAsync();
        }
        var results = await Task.WhenAll(AcceptAsync(fixture, fixture.Patients[0].UserAccountId, first),
            AcceptAsync(fixture, fixture.Patients[secondPatient].UserAccountId, second));
        Assert.Single(results, result => result.Outcome == ProposalResponseOutcome.Success);
        Assert.Single(results, result => result.Outcome == ProposalResponseOutcome.SlotUnavailable);
    }

    private static AppointmentProposal Offer(Fixture fixture, int doctor, int nurse, int room) =>
        new(fixture.Doctors[doctor].Id, fixture.Facility.Id, fixture.Rooms[room].Id,
            Start, Start.AddMinutes(45), Start.AddHours(-1), nurseId: fixture.Nurses[nurse].Id);

    private static async Task VerifyCompetingResponsesAsync(bool requestAnotherSlot)
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy());
        var id = await CreateResponseFixtureAsync(fixture);
        var owner = fixture.Patients[0].UserAccountId;
        await using var scope = fixture.Services.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<IAppointmentProposalResponseService>();
        var accept = AcceptAsync(fixture, owner, id);
        var other = requestAnotherSlot ? service.RequestAnotherSlotAsync(owner, id, default)
            : service.RejectAsync(owner, id, "Cannot attend", default);
        var results = await Task.WhenAll(accept, other);
        Assert.Single(results, result => result.Outcome == ProposalResponseOutcome.Success);
        Assert.Single(results, result => result.Outcome is ProposalResponseOutcome.NotActionable or ProposalResponseOutcome.InvalidState);
    }

    private sealed class FailingNotificationRepository : INotificationRepository
    {
        public void Add(Notification notification) => throw new InvalidOperationException("Fixture notification failure.");
    }

    private sealed class CommitFault
    {
        public bool Enabled { get; set; }
        public bool Triggered { get; set; }
    }

    private sealed class CommitFaultUnitOfWork(IUnitOfWork inner, CommitFault fault) : IUnitOfWork
    {
        public Task BeginTransactionAsync(CancellationToken ct = default) => inner.BeginTransactionAsync(ct);
        public Task<int> SaveChangesAsync(CancellationToken ct = default) => inner.SaveChangesAsync(ct);
        public Task RollbackTransactionAsync(CancellationToken ct = default) => inner.RollbackTransactionAsync(ct);
        public async Task CommitTransactionAsync(CancellationToken ct = default)
        {
            await inner.CommitTransactionAsync(ct);
            if (fault.Enabled)
            {
                fault.Enabled = false;
                fault.Triggered = true;
                throw new IOException("Fixture lost the commit response.");
            }
        }
    }

    private static async Task<ProposalResponseResult> AcceptAsync(Fixture fixture, Guid owner, Guid id)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAppointmentProposalResponseService>()
            .AcceptAsync(owner, id, CancellationToken.None);
    }
}
