using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.AppointmentRequests;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Requests;
using HospitalManagement.Application.Features.AppointmentRequests.Services;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.Scheduling.Rooms.Enums;
using HospitalManagement.Domain.Triage.Enums;

namespace HospitalManagement.Triage.Tests;

public sealed class VisitSchedulingPolicyTests
{
    [Theory]
    [InlineData(VisitType.Consultation, 45, true, true, RoomType.Consultation)]
    [InlineData(VisitType.FollowUp, 30, true, false, RoomType.Consultation)]
    [InlineData(VisitType.Lab, 30, false, false, RoomType.Laboratory)]
    [InlineData(VisitType.Immunization, 30, false, true, RoomType.Treatment)]
    [InlineData(VisitType.Procedure, 60, true, true, RoomType.Procedure)]
    public void PolicyReadsRequirementsAndPreservesThirtyMinuteUrgentAndSoonSlots(
        VisitType visitType, int minutes, bool doctor, bool nurse, RoomType room)
    {
        var options = Options(visitType, minutes, doctor.ToString(), nurse, room);
        Assert.True(AppointmentProposalPolicy.TryReadRequirements(options, visitType, out var requirements, out var duration));
        Assert.Equal(doctor, requirements.RequiresDoctor);
        Assert.Equal(nurse, requirements.RequiresNurse);
        Assert.True(requirements.RequiresRoom);
        Assert.Equal(room, requirements.RoomType);
        Assert.Equal(TimeSpan.FromMinutes(minutes), duration);
        foreach (var band in new[] { UrgencyBand.Soon, UrgencyBand.Urgent })
        {
            Assert.True(AppointmentProposalPolicy.TryReadRequirements(options, visitType, out _, out duration, band));
            Assert.Equal(TimeSpan.FromMinutes(30), duration);
        }
    }

    [Theory]
    [InlineData(VisitType.Lab, null)]
    [InlineData(VisitType.Lab, "true")]
    [InlineData(VisitType.Lab, "maybe")]
    [InlineData(VisitType.Consultation, "false")]
    public void InvalidOrContradictoryDoctorRequirementIsRejected(VisitType visitType, string? requiresDoctor)
    {
        var options = Options(visitType, 30, requiresDoctor, false, RoomType.Laboratory);
        Assert.False(AppointmentProposalPolicy.TryReadRequirements(options, visitType, out _, out _));
    }

    [Theory]
    [InlineData(VisitType.Consultation)]
    [InlineData(VisitType.FollowUp)]
    [InlineData(VisitType.Lab)]
    [InlineData(VisitType.Immunization)]
    [InlineData(VisitType.Procedure)]
    public void EverySubmittedVisitRequiresFacility(VisitType visitType)
    {
        var validator = new AppointmentRequestValidation();
        var input = Input(visitType, facilityId: null, doctorId: null, department: null);
        Assert.Null(validator.Validate(input, true, new(0, 90, 24), Now, null, new Dictionary<Guid, ClinicalCatalogueEntry>()));
        Assert.Contains("appointmentPreferences.preferredFacilityId", validator.Errors.Keys);
    }

    [Theory]
    [InlineData(VisitType.Consultation)]
    [InlineData(VisitType.FollowUp)]
    [InlineData(VisitType.Procedure)]
    public void DoctorBasedSubmissionRequiresDepartmentAndAllowsNoDoctorPreference(VisitType visitType)
    {
        var validator = new AppointmentRequestValidation();
        var input = Input(visitType, Guid.NewGuid().ToString(), doctorId: null, department: null);
        Assert.Null(validator.Validate(input, true, new(0, 90, 24), Now, null, new Dictionary<Guid, ClinicalCatalogueEntry>()));
        Assert.DoesNotContain("appointmentPreferences.preferredDoctorId", validator.Errors.Keys);
        Assert.Contains("appointmentPreferences.department", validator.Errors.Keys);

        var withDepartment = new AppointmentRequestValidation().Validate(
            Input(visitType, Guid.NewGuid().ToString(), doctorId: null, department: "General Medicine"),
            true, new(0, 90, 24), Now, null, new Dictionary<Guid, ClinicalCatalogueEntry>());
        Assert.NotNull(withDepartment);
        Assert.Null(withDepartment.Preferences.PreferredDoctorId);
    }

    [Theory]
    [InlineData(VisitType.Lab)]
    [InlineData(VisitType.Immunization)]
    public void DoctorlessSubmissionIgnoresStaleDoctorAndDepartment(VisitType visitType)
    {
        var validator = new AppointmentRequestValidation();
        var input = Input(visitType, Guid.NewGuid().ToString(), "stale", new string('x', 101));
        var result = validator.Validate(input, true, new(0, 90, 24), Now, null, new Dictionary<Guid, ClinicalCatalogueEntry>());
        Assert.NotNull(result);
        Assert.Null(result.Preferences.PreferredDoctorId);
        Assert.Null(result.Preferences.Department);
    }

    private static readonly DateTimeOffset Now = new(2026, 12, 16, 0, 0, 0, TimeSpan.Zero);

    private static SubmitAppointmentRequestInput Input(VisitType visitType, string? facilityId, string? doctorId, string? department) =>
        new(new(new(null, "Test visit"), new([], "Test symptom"), 1, null, visitType.ToString()),
            new(new([], null), new([], null), new("NoKnownAllergies", [], null), null),
            new("2026-12-17", null, "Any", doctorId, facilityId, department), true, true);

    private static AppointmentProposalOptions Options(VisitType visitType, int minutes, string? doctor, bool nurse, RoomType room) =>
        new()
        {
            LifetimeMinutes = "60",
            VisitTypes = new()
            {
                [visitType.ToString()] = new()
                {
                    DurationMinutes = minutes.ToString(),
                    RequiresDoctor = doctor,
                    RequiresNurse = nurse.ToString(),
                    RequiresRoom = "true",
                    RoomType = room.ToString()
                }
            }
        };
}
