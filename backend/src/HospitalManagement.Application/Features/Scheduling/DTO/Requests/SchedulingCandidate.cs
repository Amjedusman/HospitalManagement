using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.AppointmentRequests.Rules;
using HospitalManagement.Domain.Appointments.Aggregates;
using HospitalManagement.Domain.Appointments.ValueObjects;
using HospitalManagement.Domain.Scheduling.Rooms.Enums;
using HospitalManagement.Domain.Scheduling.Rooms.ValueObjects;

namespace HospitalManagement.Application.Features.Scheduling.DTO.Requests;

public sealed record SchedulingResources(Guid PatientId, Guid FacilityId, Guid? DoctorId, Guid? NurseId, Guid? RoomId)
{
    public static SchedulingResources From(Appointment appointment) =>
        new(appointment.PatientId, appointment.FacilityId, appointment.DoctorId, appointment.NurseId, appointment.RoomId);
}

public sealed record VisitSchedulingRequirements(
    VisitType VisitType,
    bool RequiresNurse = false,
    bool RequiresRoom = false,
    string? DoctorSpecialty = null,
    string? NurseSpecialty = null,
    RoomType? RoomType = null,
    IReadOnlyList<ResourceRequirement>? AdditionalResources = null)
{
    public bool RequiresDoctor => VisitTypeResourceRule.RequiresDoctor(VisitType);

    internal Guid? RequiredFacilityId { get; init; }
    internal string? DoctorDepartment { get; init; }
    internal bool RequiresExactSlots { get; init; }
}

public sealed record SchedulingCandidate(
    SchedulingResources Resources, AppointmentSchedule Schedule, VisitSchedulingRequirements Requirements)
{
    public AppointmentSchedule ProtectedSchedule => Requirements.RequiresExactSlots
        ? ProtectWholeAvailabilitySlots(Schedule)
        : Schedule;

    internal static AppointmentSchedule ProtectWholeAvailabilitySlots(AppointmentSchedule schedule) =>
        new(schedule.Start, schedule.Start.AddTicks(
            (long)Math.Ceiling((decimal)(schedule.End - schedule.Start).Ticks / TimeSpan.FromMinutes(30).Ticks)
            * TimeSpan.FromMinutes(30).Ticks));
}
