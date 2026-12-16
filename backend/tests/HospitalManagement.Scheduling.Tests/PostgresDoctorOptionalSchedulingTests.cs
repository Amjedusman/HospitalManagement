using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Application.Features.AppointmentRequests.Interfaces;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Domain.Scheduling.Availability.Enums;
using HospitalManagement.Domain.Scheduling.Rooms.Enums;
using HospitalManagement.Domain.Triage.Enums;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace HospitalManagement.Scheduling.Tests;

public sealed partial class PostgresSchedulingTests
{
    [PostgresFact]
    public Task LabConfirmsWithOnlyLaboratoryRoom() =>
        VerifyConfiguredVisitAsync(VisitType.Lab, RoomType.Laboratory, false, false, 30);

    [PostgresFact]
    public Task ImmunizationConfirmsWithNurseAndTreatmentRoom() =>
        VerifyConfiguredVisitAsync(VisitType.Immunization, RoomType.Treatment, false, true, 30);

    [PostgresFact]
    public Task ProcedureConfirmsForSixtyMinutes() =>
        VerifyConfiguredVisitAsync(VisitType.Procedure, RoomType.Procedure, true, true, 60);

    [PostgresFact]
    public Task LabCannotUseConsultationRoom() =>
        VerifyNoProposalAsync(VisitType.Lab, RoomType.Consultation);

    [PostgresFact]
    public Task LabCannotUseLaboratoryRoomWithoutAvailability() =>
        VerifyNoProposalAsync(VisitType.Lab, RoomType.Laboratory, roomAvailable: false);

    [PostgresFact]
    public Task ImmunizationCannotUseConsultationRoom() =>
        VerifyNoProposalAsync(VisitType.Immunization, RoomType.Consultation);

    [PostgresFact]
    public Task ImmunizationCannotProposeWithoutNurseAvailability() =>
        VerifyNoProposalAsync(VisitType.Immunization, RoomType.Treatment, nurseAvailable: false);

    [PostgresFact]
    public Task ProcedureCannotProposeWithoutNurseAvailability() =>
        VerifyNoProposalAsync(VisitType.Procedure, RoomType.Procedure, nurseAvailable: false);

    [PostgresFact]
    public Task ConsultationCannotProposeWithoutNurseAvailability() =>
        VerifyNoProposalAsync(VisitType.Consultation, RoomType.Consultation, nurseAvailable: false);

    [PostgresFact]
    public async Task DoctorlessPriorityUsesRealRoomOverlap()
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy(), roomType: RoomType.Laboratory,
            includeDoctorAvailability: false, includeNurseAvailability: false);
        var routine = await SeedFinalTriageAsync(fixture, TriageDecision.Routine, UrgencyBand.Routine, visitType: VisitType.Lab);
        var soon = await SeedFinalTriageAsync(fixture, TriageDecision.Soon, UrgencyBand.Soon, patientIndex: 1, visitType: VisitType.Lab);
        var owner = fixture.Patients[0].UserAccountId;
        var otherOwner = fixture.Patients[1].UserAccountId;
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var routineRequest = await db.AppointmentRequests.SingleAsync(item => item.Id == routine);
        var soonRequest = await db.AppointmentRequests.SingleAsync(item => item.Id == soon);
        routineRequest.CreateProposal(new(null, fixture.Facility.Id, fixture.Rooms[0].Id, Start, Start.AddMinutes(30), Start.AddHours(-1)));
        soonRequest.CreateProposal(new(null, fixture.Facility.Id, fixture.Rooms[0].Id, Start, Start.AddMinutes(30), Start.AddHours(-1)));
        await db.SaveChangesAsync();

        Assert.Equal(ProposalResponseOutcome.SlotUnavailable, (await AcceptAsync(fixture, owner, routine)).Outcome);
        Assert.Equal(ProposalResponseOutcome.Success, (await AcceptAsync(fixture, otherOwner, soon)).Outcome);
        Assert.Equal(ProposalResponseOutcome.SlotUnavailable, (await AcceptAsync(fixture, owner, routine)).Outcome);

        var next = await SeedFinalTriageAsync(fixture, TriageDecision.Routine, UrgencyBand.Routine, visitType: VisitType.Lab);
        var nextRequest = await db.AppointmentRequests.SingleAsync(item => item.Id == next);
        nextRequest.CreateProposal(new(null, fixture.Facility.Id, fixture.Rooms[1].Id, Start.AddMinutes(30),
            Start.AddHours(1), Start.AddHours(-1)));
        var unrelated = await SeedFinalTriageAsync(fixture, TriageDecision.Soon, UrgencyBand.Soon, patientIndex: 1,
            visitType: VisitType.Lab);
        var unrelatedRequest = await db.AppointmentRequests.SingleAsync(item => item.Id == unrelated);
        unrelatedRequest.CreateProposal(new(null, fixture.Facility.Id, fixture.Rooms[0].Id, Start.AddMinutes(30),
            Start.AddHours(1), Start.AddHours(-1)));
        await db.SaveChangesAsync();

        Assert.Equal(ProposalResponseOutcome.Success, (await AcceptAsync(fixture, owner, next)).Outcome);
    }

    private static async Task VerifyConfiguredVisitAsync(VisitType visitType, RoomType roomType, bool doctorRequired,
        bool nurseRequired, int minutes)
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy(), roomType: roomType,
            includeDoctorAvailability: doctorRequired, includeNurseAvailability: nurseRequired);
        var id = await SeedFinalTriageAsync(fixture, TriageDecision.Routine, UrgencyBand.Routine, visitType: visitType);
        var owner = fixture.Patients[0].UserAccountId;
        Assert.Equal(ProposalGenerationOutcome.Created, (await GenerateAsync(fixture, owner, id)).Outcome);

        var accepted = await AcceptAsync(fixture, owner, id);
        Assert.Equal(ProposalResponseOutcome.Success, accepted.Outcome);
        Assert.Equal(accepted, await AcceptAsync(fixture, owner, id));

        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var appointment = await db.Appointments.AsNoTracking().SingleAsync(item => item.AppointmentRequestId == id);
        Assert.Equal(visitType, appointment.VisitType);
        Assert.Equal(doctorRequired, appointment.DoctorId.HasValue);
        Assert.Equal(nurseRequired, appointment.NurseId.HasValue);
        Assert.NotNull(appointment.RoomId);
        Assert.Equal(TimeSpan.FromMinutes(minutes), appointment.Schedule.Duration);

        var protectedRows = await db.Availability.Where(row => row.BookedAppointmentId == appointment.Id).ToListAsync();
        var requiredResources = 1 + (doctorRequired ? 1 : 0) + (nurseRequired ? 1 : 0);
        Assert.Equal(((minutes + 29) / 30) * requiredResources, protectedRows.Count);
        if (!doctorRequired)
        {
            Assert.DoesNotContain(protectedRows, row => row.ResourceType == AvailabilityResourceType.Doctor);
            var patientRequests = scope.ServiceProvider.GetRequiredService<IAppointmentRequestService>();
            var status = await patientRequests.GetStatusAsync(owner, id, CancellationToken.None);
            Assert.Equal("Not assigned", status.Value!.Appointment!.Slot.Doctor);
        }
    }

    private static async Task VerifyNoProposalAsync(VisitType visitType, RoomType roomType, bool nurseAvailable = true,
        bool roomAvailable = true)
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy(), roomType: roomType,
            includeNurseAvailability: nurseAvailable, includeRoomAvailability: roomAvailable);
        var id = await SeedFinalTriageAsync(fixture, TriageDecision.Routine, UrgencyBand.Routine, visitType: visitType);
        var owner = fixture.Patients[0].UserAccountId;
        Assert.Equal(ProposalGenerationOutcome.NoSuitableCandidate, (await GenerateAsync(fixture, owner, id)).Outcome);
    }
}
