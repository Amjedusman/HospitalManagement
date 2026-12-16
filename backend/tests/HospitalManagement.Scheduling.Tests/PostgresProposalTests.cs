using HospitalManagement.Application.Features.AppointmentRequests;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Application.Features.AppointmentRequests.Interfaces;
using HospitalManagement.Domain.AppointmentRequests.Aggregates;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Domain.Appointments.Aggregates;
using HospitalManagement.Domain.Scheduling.Availability.Enums;
using HospitalManagement.Domain.Scheduling.Rooms.Enums;
using HospitalManagement.Domain.Triage.Aggregates;
using HospitalManagement.Domain.Triage.Enums;
using HospitalManagement.Domain.Triage.Rules;
using HospitalManagement.Domain.Triage.ValueObjects;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HospitalManagement.Scheduling.Tests;

public sealed partial class PostgresSchedulingTests
{
    [PostgresFact]
    public async Task DoctorOptionsRequireBothFacilityAssignmentAndDepartment()
    {
        await using var fixture = await Fixture.CreateAsync(otherDoctorDepartment: "Cardiology");
        var unrelatedFacilities = await PostgresDoctorRegistrationTests.SeedRegistrationFacilitiesAsync(fixture.Services);
        await using var scope = fixture.Services.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<IAppointmentRequestService>();
        var owner = fixture.Patients[0].UserAccountId;

        var matches = await service.GetDoctorOptionsAsync(owner, fixture.Facility.Id, "  gEnErAl medicine ", default);
        Assert.Equal(AppointmentRequestOutcome.Success, matches.Outcome);
        Assert.Equal(fixture.Doctors[0].Id, Assert.Single(matches.Value!).Id);

        var other = await service.GetDoctorOptionsAsync(owner, unrelatedFacilities[0], "General Medicine", default);
        Assert.Equal(AppointmentRequestOutcome.Success, other.Outcome);
        Assert.Empty(other.Value!);

        Assert.Equal(AppointmentRequestOutcome.Invalid,
            (await service.GetDoctorOptionsAsync(owner, Guid.NewGuid(), "General Medicine", default)).Outcome);
        Assert.Equal(AppointmentRequestOutcome.Forbidden,
            (await service.GetDoctorOptionsAsync(fixture.Doctors[0].UserAccountId, fixture.Facility.Id, "General Medicine", default)).Outcome);
    }

    [PostgresFact]
    public async Task DepartmentFiltersEarlierDoctorsAndVisitCompatibilityDoesNotBlockConfirmation()
    {
        var options = ProposalPolicy();
        await using var fixture = await Fixture.CreateAsync(options, laterPreferredDoctor: true,
            otherDoctorDepartment: "Cardiology");
        var owner = fixture.Patients[0].UserAccountId;
        var requestId = await SeedFinalTriageAsync(fixture, TriageDecision.Soon, UrgencyBand.Soon,
            visitType: VisitType.FollowUp, department: " general medicine ");

        Assert.Equal(ProposalGenerationOutcome.Created, (await GenerateAsync(fixture, owner, requestId)).Outcome);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var request = await db.AppointmentRequests.AsNoTracking().SingleAsync(item => item.Id == requestId);
        Assert.Equal("general medicine", request.AppointmentPreferences.Department);
        var proposal = Assert.IsType<AppointmentProposal>(request.Proposal);
        Assert.Equal(fixture.Facility.Id, proposal.FacilityId);
        Assert.Equal(fixture.Doctors[0].Id, proposal.DoctorId);
        Assert.Equal(Start.AddMinutes(30), proposal.Start);
        Assert.False(await db.Appointments.AnyAsync(item => item.AppointmentRequestId == requestId));
        Assert.Equal(ProposalResponseOutcome.Success, (await AcceptAsync(fixture, owner, requestId)).Outcome);
        Assert.True(await db.Appointments.AnyAsync(item => item.AppointmentRequestId == requestId));
    }

    [PostgresFact]
    public async Task FollowUpUsesConsultationRoomWithoutBookingNurse()
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy(), includeNurseAvailability: false);
        var owner = fixture.Patients[0].UserAccountId;
        var requestId = await SeedFinalTriageAsync(fixture, TriageDecision.Routine, UrgencyBand.Routine,
            visitType: VisitType.FollowUp);

        Assert.Equal(ProposalGenerationOutcome.Created, (await GenerateAsync(fixture, owner, requestId)).Outcome);
        Assert.Equal(ProposalResponseOutcome.Success, (await AcceptAsync(fixture, owner, requestId)).Outcome);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var appointment = await db.Appointments.AsNoTracking().SingleAsync(item => item.AppointmentRequestId == requestId);
        Assert.Equal(VisitType.FollowUp, appointment.VisitType);
        Assert.Null(appointment.NurseId);
        Assert.Equal(TimeSpan.FromMinutes(30), appointment.Schedule.Duration);
    }

    [PostgresFact]
    public async Task ConcurrentProposalsReuseOneSuggestionWithoutReservingResources()
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy());
        var requestId = await SeedFinalTriageAsync(fixture, TriageDecision.Routine, UrgencyBand.Routine);
        var owner = fixture.Patients[0].UserAccountId;
        Assert.Equal(ProposalGenerationOutcome.Ineligible,
            (await GenerateAsync(fixture, fixture.Patients[1].UserAccountId, requestId)).Outcome);

        var results = await Task.WhenAll(GenerateAsync(fixture, owner, requestId), GenerateAsync(fixture, owner, requestId));
        Assert.Single(results.Where(result => result.Outcome == ProposalGenerationOutcome.Created));
        Assert.Single(results.Where(result => result.Outcome == ProposalGenerationOutcome.Reused));

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var request = await db.AppointmentRequests.AsNoTracking().SingleAsync(item => item.Id == requestId);
        var proposal = Assert.IsType<AppointmentProposal>(request.Proposal);
        Assert.Equal(AppointmentRequestStatus.ProposalSent, request.Status);
        Assert.Equal(fixture.Facility.Id, proposal.FacilityId);
        Assert.Equal(fixture.Doctors[0].Id, proposal.DoctorId);
        Assert.NotNull(proposal.NurseId);
        Assert.NotNull(proposal.RoomId);
        Assert.Equal(Start.AddHours(-1), proposal.Start);
        Assert.Equal(TimeSpan.FromMinutes(45), proposal.End - proposal.Start);
        Assert.True(proposal.ExpiresAt < proposal.Start);
        Assert.False(await db.Appointments.AnyAsync(item => item.PatientId == fixture.Patients[0].Id));
        Assert.False(await db.Availability.AnyAsync(item => item.Status == AvailabilityStatus.Booked &&
            (item.FacilityId == fixture.Facility.Id || item.ResourceId == proposal.RoomId)));
        var assessment = await db.TriageAssessments.Include(item => item.DecisionHistory).SingleAsync(item => item.AppointmentRequestId == requestId);
        Assert.Single(assessment.DecisionHistory);
    }

    [PostgresFact]
    public async Task MissingPolicyLeavesTriageIntactAndEmergencyCannotGenerate()
    {
        await using var fixture = await Fixture.CreateAsync();
        var owner = fixture.Patients[0].UserAccountId;
        var routine = await SeedFinalTriageAsync(fixture, TriageDecision.Routine, UrgencyBand.Routine);
        var emergency = await SeedFinalTriageAsync(fixture, TriageDecision.ReferToClinicalStaff, UrgencyBand.Emergency);

        Assert.Equal(ProposalGenerationOutcome.ConfigurationInvalid, (await GenerateAsync(fixture, owner, routine)).Outcome);
        Assert.Equal(ProposalGenerationOutcome.Ineligible, (await GenerateAsync(fixture, owner, emergency)).Outcome);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var request = await db.AppointmentRequests.SingleAsync(item => item.Id == routine);
        Assert.Equal(AppointmentRequestStatus.Triaged, request.Status);
        Assert.Null(request.Proposal);
        var assessment = await db.TriageAssessments.Include(item => item.DecisionHistory).SingleAsync(item => item.AppointmentRequestId == routine);
        Assert.Single(assessment.DecisionHistory);
    }

    [PostgresFact]
    public async Task RoutinePrefersDoctorWhileSoonTakesEarlierBoundary()
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy(), laterPreferredDoctor: true);
        var owner = fixture.Patients[0].UserAccountId;
        var routine = await SeedFinalTriageAsync(fixture, TriageDecision.Routine, UrgencyBand.Routine);
        var soon = await SeedFinalTriageAsync(fixture, TriageDecision.Soon, UrgencyBand.Soon);

        Assert.Equal(ProposalGenerationOutcome.Created, (await GenerateAsync(fixture, owner, routine)).Outcome);
        Assert.Equal(ProposalGenerationOutcome.Created, (await GenerateAsync(fixture, owner, soon)).Outcome);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var routineProposal = (await db.AppointmentRequests.SingleAsync(item => item.Id == routine)).Proposal!;
        var soonProposal = (await db.AppointmentRequests.SingleAsync(item => item.Id == soon)).Proposal!;
        Assert.Equal(fixture.Doctors[0].Id, routineProposal.DoctorId);
        Assert.Equal(Start.AddMinutes(30), routineProposal.Start);
        Assert.Equal(Start.AddHours(-1), soonProposal.Start);
        Assert.Equal(TimeSpan.FromMinutes(30), soonProposal.End - soonProposal.Start);
        Assert.NotEqual(fixture.Doctors[0].Id, soonProposal.DoctorId);
    }

    [PostgresFact]
    public async Task ProposalUsesFirstExactSlotAfterExistingOccupancy()
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy());
        var occupancyEnd = Start.AddMinutes(-23);
        var appointment = new Appointment(fixture.Patients[1].Id, fixture.Doctors[0].Id, fixture.Facility.Id,
            fixture.Rooms[0].Id, new(Start.AddHours(-1), occupancyEnd), "Occupied scheduling fixture", VisitType.Consultation,
            nurseId: fixture.Nurses[0].Id);
        Assert.True((await TryReserveAsync(fixture, appointment, CancellationToken.None)).IsSchedulable);

        var requestId = await SeedFinalTriageAsync(fixture, TriageDecision.Routine, UrgencyBand.Routine);
        Assert.Equal(ProposalGenerationOutcome.Created,
            (await GenerateAsync(fixture, fixture.Patients[0].UserAccountId, requestId)).Outcome);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var proposal = (await db.AppointmentRequests.SingleAsync(item => item.Id == requestId)).Proposal!;
        Assert.Equal(fixture.Doctors[0].Id, proposal.DoctorId);
        Assert.Equal(Start, proposal.Start);
    }

    [PostgresFact]
    public async Task ExpiredProposalIsPreserved()
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy());
        var requestId = await SeedFinalTriageAsync(fixture, TriageDecision.Routine, UrgencyBand.Routine, expiredProposal: true);

        var result = await GenerateAsync(fixture, fixture.Patients[0].UserAccountId, requestId);
        Assert.Equal(ProposalGenerationOutcome.ExistingProposalPreserved, result.Outcome);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var request = await db.AppointmentRequests.SingleAsync(item => item.Id == requestId);
        Assert.Equal(Start.AddDays(-2), request.Proposal!.ExpiresAt);
        Assert.Equal(ProposalStatus.Pending, request.Proposal.Status);
        Assert.True(request.Proposal.IsExpired(Start.AddDays(-1)));
    }

    private static AppointmentProposalOptions ProposalPolicy() => new()
    {
        LifetimeMinutes = "60",
        VisitTypes = new()
        {
            ["Consultation"] = new() { DurationMinutes = "45", RequiresDoctor = "true", RequiresNurse = "true", RequiresRoom = "true", RoomType = "Consultation" },
            ["FollowUp"] = new() { DurationMinutes = "30", RequiresDoctor = "true", RequiresNurse = "false", RequiresRoom = "true", RoomType = "Consultation" },
            ["Lab"] = new() { DurationMinutes = "30", RequiresDoctor = "false", RequiresNurse = "false", RequiresRoom = "true", RoomType = "Laboratory" },
            ["Immunization"] = new() { DurationMinutes = "30", RequiresDoctor = "false", RequiresNurse = "true", RequiresRoom = "true", RoomType = "Treatment" },
            ["Procedure"] = new() { DurationMinutes = "60", RequiresDoctor = "true", RequiresNurse = "true", RequiresRoom = "true", RoomType = "Procedure" }
        }
    };

    private static async Task<AppointmentProposalGenerationResult> GenerateAsync(Fixture fixture, Guid accountId, Guid requestId)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IAppointmentProposalService>()
            .GenerateAsync(accountId, requestId, CancellationToken.None);
    }

    private static async Task<Guid> SeedFinalTriageAsync(
        Fixture fixture, TriageDecision decision, UrgencyBand band, bool expiredProposal = false, int patientIndex = 0,
        VisitType visitType = VisitType.Consultation, string? department = null, DateOnly? preferredDate = null)
    {
        var selection = new ClinicalSelection([new(Guid.NewGuid(), "test", "Test")], null);
        var empty = new ClinicalSelection([], null);
        var requiresDoctor = visitType is not (VisitType.Lab or VisitType.Immunization);
        var request = new AppointmentRequest(fixture.Patients[patientIndex].Id,
            new VisitDetails(new VisitSelections(selection, selection), 1, null, visitType),
            new ClinicalContext(new ClinicalContextSelections(empty, empty, new AllergyReport(AllergyReportStatus.NoKnownAllergies, empty))),
            new AppointmentPreferences(preferredDate ?? DateOnly.FromDateTime(Start.UtcDateTime),
                preferredDoctorId: requiresDoctor ? fixture.Doctors[0].Id : null,
                preferredFacilityId: fixture.Facility.Id, department: requiresDoctor ? department ?? "General Medicine" : null),
            TriageConsent.Granted());
        request.Submit();
        request.StartValidation();
        request.RecordValidationOutcome(true);
        var assessment = RecordSchedulingAssessment(request, decision, band);

        if (expiredProposal)
        {
            var proposal = new AppointmentProposal(fixture.Doctors[0].Id, fixture.Facility.Id, null,
                Start, Start.AddHours(1), Start.AddDays(-2));
            request.CreateProposal(proposal);
        }

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        db.AppointmentRequests.Add(request);
        db.TriageAssessments.Add(assessment);
        await db.SaveChangesAsync();
        return request.Id;
    }

    private static TriageAssessment RecordSchedulingAssessment(AppointmentRequest request, TriageDecision decision, UrgencyBand band)
    {
        request.RecordTriageDecision(decision, urgency: band);
        var assessment = new TriageAssessment(request.Id);
        var attempt = new TriageAttempt(TriageAttemptOutcome.Decided, TriageInferenceStatus.Success,
            "score_policy_applied", TriageDecisionPolicy.Id, TriageDecisionPolicy.Version,
            MappingVersion: null, ContractVersion: null, CorrelationId: null, Input: null,
            ModelId: null, ModelVersion: null, Score: null, LatencyMs: null, EmergencyMatched: false,
            MatchedRules: [], Band: band, Explanation: "Scheduling fixture", Factors: [], EmergencyGuidance: null,
            RequiresFreeTextReview: false, Retryable: false, EmergencyPolicyVersion: null, ModelCompatibilityEvidence: null);
        assessment.RecordAttempt(attempt, decision);
        return assessment;
    }
}
