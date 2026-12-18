using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Application.Features.AppointmentRequests.Interfaces;
using HospitalManagement.Application.Features.Appointments.DTO.Responses;
using HospitalManagement.Application.Features.Appointments.Interfaces;
using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.Appointments.Enums;
using HospitalManagement.Domain.Scheduling.Availability.Enums;
using HospitalManagement.Domain.Scheduling.Rooms.Enums;
using HospitalManagement.Domain.Triage.Enums;
using HospitalManagement.Infrastructure.Persistence;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HospitalManagement.Scheduling.Tests;

public sealed partial class PostgresSchedulingTests
{
    [PostgresFact]
    public Task CancellationReleasesConsultationSlotsAtExactCutoff() =>
        VerifyCancellationAsync(VisitType.Consultation, RoomType.Consultation, 6, atCutoff: true);

    [PostgresFact]
    public Task CancellationReleasesFollowUpSlots() =>
        VerifyCancellationAsync(VisitType.FollowUp, RoomType.Consultation, 2);

    [PostgresFact]
    public Task CancellationReleasesLabRoomSlots() =>
        VerifyCancellationAsync(VisitType.Lab, RoomType.Laboratory, 1);

    [PostgresFact]
    public Task CancellationReleasesDoctorlessImmunizationSlots() =>
        VerifyCancellationAsync(VisitType.Immunization, RoomType.Treatment, 2);

    [PostgresFact]
    public Task CancellationReleasesProcedureSlots() =>
        VerifyCancellationAsync(VisitType.Procedure, RoomType.Procedure, 6);

    [PostgresFact]
    public async Task CutoffAndOwnershipAreEnforcedWithoutReleasingSlots()
    {
        var clock = new CancellationClock(Start.AddDays(-2));
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy(), configure: services => services.AddSingleton<TimeProvider>(clock));
        var owner = fixture.Patients[0].UserAccountId;
        var requestId = await CreateResponseFixtureAsync(fixture);
        var accepted = await AcceptAsync(fixture, owner, requestId);
        Assert.Equal(ProposalResponseOutcome.Success, accepted.Outcome);
        var id = accepted.Value!.AppointmentId!.Value;

        Assert.Equal(AppointmentCancellationOutcome.NotFound,
            (await CancelAsync(fixture, fixture.Patients[1].UserAccountId, id)).Outcome);
        Assert.Equal(AppointmentCancellationOutcome.NotFound, (await CancelAsync(fixture, owner, Guid.NewGuid())).Outcome);
        Assert.Equal(AppointmentCancellationOutcome.Forbidden,
            (await CancelAsync(fixture, fixture.Doctors[0].UserAccountId, id)).Outcome);

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var appointment = await db.Appointments.AsNoTracking().SingleAsync(item => item.Id == id);
        clock.Now = appointment.Schedule.Start.AddHours(-24).AddTicks(1);
        Assert.Equal(AppointmentCancellationOutcome.WindowClosed, (await CancelAsync(fixture, owner, id)).Outcome);
        clock.Now = appointment.Schedule.Start.AddTicks(1);
        Assert.Equal(AppointmentCancellationOutcome.WindowClosed, (await CancelAsync(fixture, owner, id)).Outcome);
        Assert.Equal(AppointmentStatus.Confirmed, (await db.Appointments.AsNoTracking().SingleAsync(item => item.Id == id)).Status);
        Assert.Equal(6, await db.Availability.CountAsync(item => item.BookedAppointmentId == id && item.Status == AvailabilityStatus.Booked));
    }

    [PostgresFact]
    public async Task ScheduledCompletedAndNoShowAppointmentsRejectPatientCancellation()
    {
        var clock = new CancellationClock(Start.AddDays(-2));
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy(), configure: services => services.AddSingleton<TimeProvider>(clock));
        var owner = fixture.Patients[0].UserAccountId;
        var scheduled = fixture.Appointment(0);
        Assert.True((await TryReserveAsync(fixture, scheduled, default)).IsSchedulable);
        Assert.Equal(AppointmentCancellationOutcome.NotConfirmed, (await CancelAsync(fixture, owner, scheduled.Id)).Outcome);

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var tracked = await db.Appointments.SingleAsync(item => item.Id == scheduled.Id);
        tracked.Confirm();
        tracked.MarkCompleted();
        await db.SaveChangesAsync();
        Assert.Equal(AppointmentCancellationOutcome.NotConfirmed, (await CancelAsync(fixture, owner, tracked.Id)).Outcome);

        var second = fixture.Appointment(1);
        Assert.True((await TryReserveAsync(fixture, second, default)).IsSchedulable);
        var noShow = await db.Appointments.SingleAsync(item => item.Id == second.Id);
        noShow.Confirm();
        noShow.MarkNoShow();
        await db.SaveChangesAsync();
        Assert.Equal(AppointmentCancellationOutcome.NotConfirmed,
            (await CancelAsync(fixture, fixture.Patients[1].UserAccountId, noShow.Id)).Outcome);
    }

    [PostgresFact]
    public async Task CancellationLocksDoNotAuthorizeAnAppointmentInsert()
    {
        await using var fixture = await Fixture.CreateAsync();
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var scheduling = scope.ServiceProvider.GetRequiredService<ISchedulingRepository>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var appointment = fixture.Appointment(0);
        await unitOfWork.BeginTransactionAsync();
        try
        {
            await scheduling.AcquireCancellationLocksAsync(SchedulingResources.From(appointment), default);
            Assert.False(db.HasGuardedSchedulingWrite);
            Assert.Throws<InvalidOperationException>(() => scheduling.StageAppointment(appointment));
            db.Appointments.Add(appointment);
            await Assert.ThrowsAsync<InvalidOperationException>(() => unitOfWork.SaveChangesAsync());
        }
        finally
        {
            await unitOfWork.RollbackTransactionAsync();
        }
    }

    [PostgresFact]
    public async Task CancellationSaveRollsBackWhenCommitFails()
    {
        var fault = new CancellationCommitFault();
        var clock = new CancellationClock(Start.AddDays(-2));
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy(), configure: services =>
        {
            services.AddSingleton<TimeProvider>(clock);
            services.AddScoped<IUnitOfWork>(provider =>
                new CancellationFaultUnitOfWork(new UnitOfWork(provider.GetRequiredService<HospitalManagementDbContext>()), fault));
        });
        var owner = fixture.Patients[0].UserAccountId;
        var requestId = await CreateResponseFixtureAsync(fixture);
        var accepted = await AcceptAsync(fixture, owner, requestId);
        Assert.Equal(ProposalResponseOutcome.Success, accepted.Outcome);
        var id = accepted.Value!.AppointmentId!.Value;

        fault.Enabled = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => CancelAsync(fixture, owner, id));

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var appointment = await db.Appointments.AsNoTracking().SingleAsync(item => item.Id == id);
        Assert.Equal(AppointmentStatus.Confirmed, appointment.Status);
        Assert.Null(appointment.CancelledAt);
        Assert.Equal(6, await db.Availability.CountAsync(item => item.BookedAppointmentId == id && item.Status == AvailabilityStatus.Booked));
    }

    [PostgresFact]
    public async Task ConcurrentCancellationAndAcceptanceReuseOnlyReleasedSlots()
    {
        var clock = new CancellationClock(Start.AddDays(-2));
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy(), configure: services => services.AddSingleton<TimeProvider>(clock));
        var owner = fixture.Patients[0].UserAccountId;
        var otherOwner = fixture.Patients[1].UserAccountId;
        var first = await PersistOfferAsync(fixture, UrgencyBand.Routine, 0, Start);
        var second = await PersistOfferAsync(fixture, UrgencyBand.Routine, 1, Start);
        var accepted = await AcceptAsync(fixture, owner, first);
        Assert.Equal(ProposalResponseOutcome.Success, accepted.Outcome);
        var id = accepted.Value!.AppointmentId!.Value;

        var cancellations = Task.WhenAll(CancelAsync(fixture, owner, id), CancelAsync(fixture, owner, id));
        var competingAcceptance = AcceptAsync(fixture, otherOwner, second);
        var results = await cancellations;
        var cancelled = Assert.Single(results, result => result.Outcome == AppointmentCancellationOutcome.Success);
        Assert.Single(results, result => result.Outcome == AppointmentCancellationOutcome.AlreadyCancelled);
        var replacement = await competingAcceptance;
        if (replacement.Outcome == ProposalResponseOutcome.SlotUnavailable)
            replacement = await AcceptAsync(fixture, otherOwner, second);
        Assert.Equal(ProposalResponseOutcome.Success, replacement.Outcome);

        clock.Now = clock.Now.AddMinutes(1);
        Assert.Equal(AppointmentCancellationOutcome.AlreadyCancelled, (await CancelAsync(fixture, owner, id)).Outcome);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var original = await db.Appointments.AsNoTracking().SingleAsync(item => item.Id == id);
        Assert.Equal(cancelled.Value!.CancelledAt, original.CancelledAt);
        Assert.Equal(AppointmentStatus.Cancelled, original.Status);
        Assert.False(await db.Availability.AnyAsync(item => item.BookedAppointmentId == id));
        Assert.Equal(6, await db.Availability.CountAsync(item => item.BookedAppointmentId == replacement.Value!.AppointmentId &&
            item.Status == AvailabilityStatus.Booked));
    }

    private static async Task VerifyCancellationAsync(VisitType visitType, RoomType roomType, int slotCount, bool atCutoff = false)
    {
        var clock = new CancellationClock(Start.AddDays(-2));
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy(), roomType: roomType,
            configure: services => services.AddSingleton<TimeProvider>(clock));
        var owner = fixture.Patients[0].UserAccountId;
        var requestId = await SeedFinalTriageAsync(fixture, TriageDecision.Routine, UrgencyBand.Routine, visitType: visitType);
        Assert.Equal(ProposalGenerationOutcome.Created, (await GenerateAsync(fixture, owner, requestId)).Outcome);
        var accepted = await AcceptAsync(fixture, owner, requestId);
        Assert.Equal(ProposalResponseOutcome.Success, accepted.Outcome);
        var id = accepted.Value!.AppointmentId!.Value;

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var original = await db.Appointments.AsNoTracking().SingleAsync(item => item.Id == id);
        if (atCutoff)
            clock.Now = original.Schedule.Start.AddHours(-24);
        var allSlots = db.Availability.AsNoTracking().Where(item => item.FacilityId == fixture.Facility.Id);
        var unrelated = await db.Availability.FirstAsync(item => item.FacilityId == fixture.Facility.Id &&
            item.Status == AvailabilityStatus.Available);
        unrelated.Block();
        await db.SaveChangesAsync();
        var before = await allSlots.OrderBy(item => item.Id)
            .Select(item => new { item.Id, item.Start, item.End, item.Status, item.BookedAppointmentId }).ToListAsync();

        var result = await CancelAsync(fixture, owner, id);

        Assert.Equal(AppointmentCancellationOutcome.Success, result.Outcome);
        Assert.Equal(clock.Now, result.Value!.CancelledAt);
        var cancelled = await db.Appointments.AsNoTracking().SingleAsync(item => item.Id == id);
        Assert.Equal(AppointmentStatus.Cancelled, cancelled.Status);
        Assert.Equal(clock.Now, cancelled.CancelledAt);
        Assert.Equal("Cancelled by patient", cancelled.CancellationReason);
        var after = await allSlots.OrderBy(item => item.Id)
            .Select(item => new { item.Id, item.Start, item.End, item.Status, item.BookedAppointmentId }).ToListAsync();
        Assert.Equal(slotCount, before.Count(item => item.BookedAppointmentId == id));
        Assert.Equal(before.Select(item => item.BookedAppointmentId == id
            ? item with { Status = AvailabilityStatus.Available, BookedAppointmentId = null }
            : item), after);

        var status = await scope.ServiceProvider.GetRequiredService<IAppointmentRequestService>()
            .GetStatusAsync(owner, requestId, default);
        Assert.Equal("AppointmentCancelled", status.Value!.PatientStage);
        Assert.Equal("Cancelled", status.Value.Appointment!.Status);
        Assert.False(status.Value.Appointment.CanCancel);
        Assert.Equal(original.Schedule.Start.AddHours(-24), status.Value.Appointment.CancellationCutoff);
        Assert.Null(status.Value.Proposal);
    }

    private static async Task<AppointmentCancellationResult> CancelAsync(Fixture fixture, Guid owner, Guid appointmentId)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAppointmentCancellationService>()
            .CancelAsync(owner, appointmentId, default);
    }

    private sealed class CancellationClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class CancellationCommitFault
    {
        public bool Enabled { get; set; }
    }

    private sealed class CancellationFaultUnitOfWork(IUnitOfWork inner, CancellationCommitFault fault) : IUnitOfWork
    {
        public Task BeginTransactionAsync(CancellationToken ct = default) => inner.BeginTransactionAsync(ct);
        public Task<int> SaveChangesAsync(CancellationToken ct = default) => inner.SaveChangesAsync(ct);
        public Task RollbackTransactionAsync(CancellationToken ct = default) => inner.RollbackTransactionAsync(ct);

        public Task CommitTransactionAsync(CancellationToken ct = default) => fault.Enabled
            ? throw new InvalidOperationException("Fixture failure before commit.")
            : inner.CommitTransactionAsync(ct);
    }
}
