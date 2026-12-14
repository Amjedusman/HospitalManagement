using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Application.Features.Scheduling.Interfaces;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Domain.Scheduling.Availability.Enums;
using HospitalManagement.Domain.Triage.Enums;
using HospitalManagement.Domain.Triage.Rules;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HospitalManagement.Scheduling.Tests;

public sealed partial class PostgresSchedulingTests
{
    [PostgresFact]
    public async Task HigherUrgencyPrecedesLowerUrgencyForAnExistingOffer()
    {
        foreach (var (higher, lower) in new[]
        {
            (UrgencyBand.Urgent, UrgencyBand.Soon), (UrgencyBand.Urgent, UrgencyBand.Routine),
            (UrgencyBand.Soon, UrgencyBand.Routine)
        })
        {
            await using var fixture = await Fixture.CreateAsync(ProposalPolicy());
            // The 09:30 contender overlaps the rounded tail of a Routine offer starting at 09:00.
            var lowerId = await PersistOfferAsync(fixture, lower, 0, Start);
            var higherId = await PersistOfferAsync(fixture, higher, 1,
                lower == UrgencyBand.Routine ? Start.AddMinutes(30) : Start);
            Assert.Equal(ProposalResponseOutcome.SlotUnavailable,
                (await AcceptAsync(fixture, fixture.Patients[0].UserAccountId, lowerId)).Outcome);
            var accepted = await AcceptAsync(fixture, fixture.Patients[1].UserAccountId, higherId);
            Assert.Equal(ProposalResponseOutcome.Success, accepted.Outcome);
            Assert.Equal(accepted, await AcceptAsync(fixture, fixture.Patients[1].UserAccountId, higherId));
        }
    }

    [PostgresFact]
    public async Task SameBandConcurrentAcceptancesBookOneOffer()
    {
        foreach (var band in new[] { UrgencyBand.Routine, UrgencyBand.Soon, UrgencyBand.Urgent })
        {
            await using var fixture = await Fixture.CreateAsync(ProposalPolicy());
            var first = await PersistOfferAsync(fixture, band, 0, Start);
            var second = await PersistOfferAsync(fixture, band, 1, Start);
            var results = await Task.WhenAll(
                AcceptAsync(fixture, fixture.Patients[0].UserAccountId, first),
                AcceptAsync(fixture, fixture.Patients[1].UserAccountId, second));
            var winner = Assert.Single(results, result => result.Outcome == ProposalResponseOutcome.Success);
            Assert.Single(results, result => result.Outcome == ProposalResponseOutcome.SlotUnavailable);
            await using var scope = fixture.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
            var booked = await db.Availability.Where(row => row.BookedAppointmentId == winner.Value!.AppointmentId)
                .ToListAsync();
            Assert.Equal(band == UrgencyBand.Routine ? 6 : 3, booked.Count);
            Assert.All(booked, row => Assert.Equal(AvailabilityStatus.Booked, row.Status));
            Assert.Single(await db.Appointments.Where(row => row.AppointmentRequestId == first ||
                row.AppointmentRequestId == second).ToListAsync());
        }
    }

    [PostgresFact]
    public async Task ExpiredHigherOfferDoesNotBlockLowerOffer()
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy());
        var lower = await PersistOfferAsync(fixture, UrgencyBand.Routine, 0, Start);
        _ = await PersistOfferAsync(fixture, UrgencyBand.Urgent, 1, Start, Start.AddDays(-2));
        Assert.Equal(ProposalResponseOutcome.Success, (await AcceptAsync(fixture,
            fixture.Patients[0].UserAccountId, lower)).Outcome);
    }

    [PostgresFact]
    public async Task UrgentWithoutEligibleResourcesRefersTheSavedRequest()
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy());
        var id = await SeedFinalTriageAsync(fixture, TriageDecision.ReferToClinicalStaff,
            UrgencyBand.Urgent, department: "No eligible specialty");
        Assert.Equal(ProposalGenerationOutcome.Referred,
            (await GenerateAsync(fixture, fixture.Patients[0].UserAccountId, id)).Outcome);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var request = await db.AppointmentRequests.SingleAsync(row => row.Id == id);
        Assert.Null(request.Proposal);
        Assert.Equal("Referred", request.Status.ToString());
        Assert.Equal(TriageDecision.ReferToClinicalStaff, request.LatestTriageDecision);
    }

    [PostgresFact]
    public async Task ConcurrentSeedingPreservesExistingPeriodsAndUsesConfiguredWeekdays()
    {
        await using var fixture = await Fixture.CreateAsync();
        await using var first = fixture.Services.CreateAsyncScope();
        await using var second = fixture.Services.CreateAsyncScope();
        var results = await Task.WhenAll(
            first.ServiceProvider.GetRequiredService<ISchedulingProvisioningService>().SeedAsync(fixture.Facility.Id, default),
            second.ServiceProvider.GetRequiredService<ISchedulingProvisioningService>().SeedAsync(fixture.Facility.Id, default));
        Assert.Single(results, result => result!.SlotsCreated > 0);
        Assert.Single(results, result => result!.SlotsCreated == 0);
        Assert.All(results, result => Assert.Equal(59, result!.LastDate.DayNumber - result.FirstDate.DayNumber));
        var db = first.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var rows = await db.Availability.AsNoTracking().Where(row => row.FacilityId == fixture.Facility.Id && row.IsSeeded).ToListAsync();
        Assert.Equal(results.Sum(result => result!.SlotsCreated), rows.Count);
        Assert.All(rows, row =>
        {
            Assert.NotEqual(DayOfWeek.Saturday, row.Date.DayOfWeek);
            Assert.NotEqual(DayOfWeek.Sunday, row.Date.DayOfWeek);
            Assert.Equal(TimeSpan.FromMinutes(30), row.End - row.Start);
            Assert.True(row.End.TimeOfDay <= TimeSpan.FromHours(12) || row.Start.TimeOfDay >= TimeSpan.FromHours(13));
        });
    }

    [PostgresFact]
    public async Task HigherOfferWithDifferentResourcesDoesNotBlockLowerOffer()
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy());
        var lower = await PersistOfferAsync(fixture, UrgencyBand.Routine, 0, Start);
        _ = await PersistOfferAsync(fixture, UrgencyBand.Urgent, 1, Start, resourceIndex: 1);
        Assert.Equal(ProposalResponseOutcome.Success,
            (await AcceptAsync(fixture, fixture.Patients[0].UserAccountId, lower)).Outcome);
    }

    [PostgresFact]
    public async Task RoundedRoutineTailCompetesAndConfirmedAppointmentIsNeverDisplaced()
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy());
        var lower = await PersistOfferAsync(fixture, UrgencyBand.Routine, 0, Start);
        var tail = Start.AddMinutes(45);
        await using (var setup = fixture.Services.CreateAsyncScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
            db.Availability.AddRange(
                new(AvailabilityResourceType.Doctor, fixture.Doctors[0].Id, tail, tail.AddMinutes(30), fixture.Facility.Id),
                new(AvailabilityResourceType.Nurse, fixture.Nurses[0].Id, tail, tail.AddMinutes(30), fixture.Facility.Id),
                new(AvailabilityResourceType.Room, fixture.Rooms[0].Id, tail, tail.AddMinutes(30), fixture.Facility.Id));
            await db.SaveChangesAsync();
        }

        var higher = await PersistOfferAsync(fixture, UrgencyBand.Urgent, 1, tail);
        Assert.Equal(ProposalResponseOutcome.SlotUnavailable,
            (await AcceptAsync(fixture, fixture.Patients[0].UserAccountId, lower)).Outcome);
        var confirmed = await AcceptAsync(fixture, fixture.Patients[1].UserAccountId, higher);
        Assert.Equal(ProposalResponseOutcome.Success, confirmed.Outcome);
        Assert.Equal(ProposalResponseOutcome.SlotUnavailable,
            (await AcceptAsync(fixture, fixture.Patients[0].UserAccountId, lower)).Outcome);
        Assert.Equal(confirmed, await AcceptAsync(fixture, fixture.Patients[1].UserAccountId, higher));
    }

    [PostgresFact]
    public async Task RejectionReleasesPrecedenceWithoutChangingAvailability()
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy());
        var lower = await PersistOfferAsync(fixture, UrgencyBand.Routine, 0, Start);
        var higher = await PersistOfferAsync(fixture, UrgencyBand.Soon, 1, Start);
        await using var scope = fixture.Services.CreateAsyncScope();
        var response = scope.ServiceProvider.GetRequiredService<HospitalManagement.Application.Features.AppointmentRequests.Interfaces.IAppointmentProposalResponseService>();
        Assert.Equal(ProposalResponseOutcome.Success,
            (await response.RejectAsync(fixture.Patients[1].UserAccountId, higher, "Unavailable", default)).Outcome);
        Assert.Equal(ProposalResponseOutcome.Success,
            (await AcceptAsync(fixture, fixture.Patients[0].UserAccountId, lower)).Outcome);
    }

    [PostgresFact]
    public async Task ConcurrentLowerAcceptanceCannotBypassAnExistingUrgentOffer()
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy());
        var lower = await PersistOfferAsync(fixture, UrgencyBand.Soon, 0, Start);
        var urgent = await PersistOfferAsync(fixture, UrgencyBand.Urgent, 1, Start);
        var results = await Task.WhenAll(AcceptAsync(fixture, fixture.Patients[0].UserAccountId, lower),
            AcceptAsync(fixture, fixture.Patients[1].UserAccountId, urgent));
        Assert.Equal(ProposalResponseOutcome.SlotUnavailable, results[0].Outcome);
        Assert.Equal(ProposalResponseOutcome.Success, results[1].Outcome);
    }

    [PostgresFact]
    public async Task CandidateSearchMovesPastAnExistingHigherPriorityOffer()
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy(), otherDoctorDepartment: "Other");
        _ = await PersistOfferAsync(fixture, UrgencyBand.Urgent, 1, Start.AddHours(-1));
        var lower = await SeedFinalTriageAsync(fixture, TriageDecision.Routine, UrgencyBand.Routine,
            department: "General Medicine");
        Assert.Equal(ProposalGenerationOutcome.Created,
            (await GenerateAsync(fixture, fixture.Patients[0].UserAccountId, lower)).Outcome);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var request = await db.AppointmentRequests.SingleAsync(row => row.Id == lower);
        Assert.Equal(Start.AddMinutes(-30), request.Proposal!.Start);
    }

    [PostgresFact]
    public async Task UrgentUsesEarlierAvailabilityAndSoonRespectsTheEarliestPreferredDate()
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy(), otherDoctorDepartment: "Other");
        var preferredDate = DateOnly.FromDateTime(Start.AddDays(1).UtcDateTime);
        var urgent = await SeedFinalTriageAsync(fixture, TriageDecision.ReferToClinicalStaff, UrgencyBand.Urgent,
            department: "General Medicine", preferredDate: preferredDate);
        var soon = await SeedFinalTriageAsync(fixture, TriageDecision.Soon, UrgencyBand.Soon, patientIndex: 1,
            department: "General Medicine", preferredDate: preferredDate);
        Assert.Equal(ProposalGenerationOutcome.Created,
            (await GenerateAsync(fixture, fixture.Patients[0].UserAccountId, urgent)).Outcome);
        Assert.Equal(ProposalGenerationOutcome.NoSuitableCandidate,
            (await GenerateAsync(fixture, fixture.Patients[1].UserAccountId, soon)).Outcome);

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var offer = (await db.AppointmentRequests.SingleAsync(row => row.Id == urgent)).Proposal!;
        Assert.Equal(Start.AddHours(-1), offer.Start);
        Assert.Equal(TimeSpan.FromMinutes(30), offer.End - offer.Start);
    }

    private static async Task<Guid> PersistOfferAsync(Fixture fixture, UrgencyBand band, int patientIndex,
        DateTimeOffset start, DateTimeOffset? expiry = null, int resourceIndex = 0)
    {
        var id = await SeedFinalTriageAsync(fixture, TriageDecisionPolicy.DecisionForBand(band),
            band, patientIndex: patientIndex, department: "General Medicine");
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var request = await db.AppointmentRequests.SingleAsync(row => row.Id == id);
        request.CreateProposal(new AppointmentProposal(fixture.Doctors[resourceIndex].Id, fixture.Facility.Id, fixture.Rooms[resourceIndex].Id,
            start, start.AddMinutes(band == UrgencyBand.Routine ? 45 : 30),
            expiry ?? Start.AddHours(-1), nurseId: fixture.Nurses[resourceIndex].Id), band);
        await db.SaveChangesAsync();
        return id;
    }
}
