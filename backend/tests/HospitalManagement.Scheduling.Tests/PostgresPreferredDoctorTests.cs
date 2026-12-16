using HospitalManagement.Application.Features.AppointmentRequests;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Requests;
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
    public Task ConsultationSupportsOptionalDoctorPreference() =>
        VerifyOptionalDoctorPreferenceAsync(VisitType.Consultation, RoomType.Consultation);

    [PostgresFact]
    public Task FollowUpSupportsOptionalDoctorPreference() =>
        VerifyOptionalDoctorPreferenceAsync(VisitType.FollowUp, RoomType.Consultation);

    [PostgresFact]
    public Task ProcedureSupportsOptionalDoctorPreference() =>
        VerifyOptionalDoctorPreferenceAsync(VisitType.Procedure, RoomType.Procedure);

    [PostgresFact]
    public async Task RoutineConsultationFallsBackWhenPreferredDoctorHasNoAvailableSlots()
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy());
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IAppointmentRequestService>();
        var preferredDoctorId = fixture.Doctors[0].Id;
        var slots = await db.Availability.Where(item => item.ResourceType == AvailabilityResourceType.Doctor &&
            item.ResourceId == preferredDoctorId).ToListAsync();
        Assert.NotEmpty(slots);
        foreach (var slot in slots)
        {
            slot.Block();
        }
        await db.SaveChangesAsync();

        var owner = fixture.Patients[0].UserAccountId;
        var proposal = await SubmitAndGenerateAsync(fixture, db, service, owner, VisitType.Consultation, preferredDoctorId);

        Assert.Equal(fixture.Doctors[1].Id, proposal.DoctorId);
        Assert.Equal(fixture.Facility.Id, proposal.FacilityId);
    }

    [PostgresFact]
    public async Task SubmissionRejectsInactiveAndMismatchedDoctorPreferences()
    {
        await using var fixture = await Fixture.CreateAsync(otherDoctorDepartment: "Cardiology");
        var otherFacilities = await PostgresDoctorRegistrationTests.SeedRegistrationFacilitiesAsync(fixture.Services);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IAppointmentRequestService>();
        var owner = fixture.Patients[0].UserAccountId;

        var wrongFacility = await service.SubmitAsync(owner, null,
            DoctorPreferenceInput(VisitType.Consultation, otherFacilities[0], fixture.Doctors[0].Id), default);
        var wrongDepartment = await service.SubmitAsync(owner, null,
            DoctorPreferenceInput(VisitType.Consultation, fixture.Facility.Id, fixture.Doctors[1].Id), default);

        var doctorAccount = await db.UserAccounts.SingleAsync(item => item.Id == fixture.Doctors[0].UserAccountId);
        doctorAccount.Deactivate();
        await db.SaveChangesAsync();

        var inactive = await service.SubmitAsync(owner, null,
            DoctorPreferenceInput(VisitType.Consultation, fixture.Facility.Id, fixture.Doctors[0].Id), default);

        foreach (var result in new[] { wrongFacility, wrongDepartment, inactive })
        {
            Assert.Equal(AppointmentRequestOutcome.Invalid, result.Outcome);
            Assert.Contains("appointmentPreferences.preferredDoctorId", result.Errors!.Keys);
        }
    }

    private static async Task VerifyOptionalDoctorPreferenceAsync(VisitType visitType, RoomType roomType)
    {
        await using var fixture = await Fixture.CreateAsync(ProposalPolicy(), laterPreferredDoctor: true, roomType: roomType);
        await using var scope = fixture.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<HospitalManagementDbContext>();
        var service = scope.ServiceProvider.GetRequiredService<IAppointmentRequestService>();
        var preferredDoctorId = fixture.Doctors[0].Id;

        var preferred = await SubmitAndGenerateAsync(fixture, db, service, fixture.Patients[0].UserAccountId, visitType, preferredDoctorId);
        Assert.Equal(preferredDoctorId, preferred.DoctorId);

        var unrestricted = await SubmitAndGenerateAsync(fixture, db, service, fixture.Patients[1].UserAccountId, visitType, null);
        Assert.Equal(fixture.Doctors[1].Id, unrestricted.DoctorId);
        Assert.True(unrestricted.Start < preferred.Start);
    }

    private static async Task<AppointmentProposal> SubmitAndGenerateAsync(Fixture fixture, HospitalManagementDbContext db,
        IAppointmentRequestService service, Guid owner, VisitType visitType, Guid? preferredDoctorId)
    {
        var input = DoctorPreferenceInput(visitType, fixture.Facility.Id, preferredDoctorId);
        var submitted = await service.SubmitAsync(owner, null, input, default);
        Assert.Equal(AppointmentRequestOutcome.Success, submitted.Outcome);
        Assert.Equal(preferredDoctorId, submitted.Value!.AppointmentPreferences.PreferredDoctorId);

        var id = submitted.Value.RequestId;
        var request = await db.AppointmentRequests.SingleAsync(item => item.Id == id);
        db.TriageAssessments.Add(RecordSchedulingAssessment(request, TriageDecision.Routine, UrgencyBand.Routine));
        await db.SaveChangesAsync();

        Assert.Equal(ProposalGenerationOutcome.Created, (await GenerateAsync(fixture, owner, id)).Outcome);
        var proposed = await db.AppointmentRequests.AsNoTracking().SingleAsync(item => item.Id == id);
        var proposal = Assert.IsType<AppointmentProposal>(proposed.Proposal);
        Assert.Equal(ProposalResponseOutcome.Success, (await AcceptAsync(fixture, owner, id)).Outcome);
        var appointment = await db.Appointments.AsNoTracking().SingleAsync(item => item.AppointmentRequestId == id);
        Assert.Equal(proposal.DoctorId, appointment.DoctorId);
        return proposal;
    }

    private static SubmitAppointmentRequestInput DoctorPreferenceInput(VisitType visitType, Guid facilityId, Guid? doctorId) =>
        new(new(new(null, "Test visit"), new([], "Test symptom"), 1, null, visitType.ToString()),
            new(new([], null), new([], null), new("NoKnownAllergies", [], null), null),
            new(Start.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                null, "Any", doctorId?.ToString(), facilityId.ToString(), "General Medicine"),
            true, true);
}
