using HospitalManagement.Domain.Appointments.ValueObjects;

namespace HospitalManagement.Application.Features.Scheduling.DTO.Responses;

public sealed record FacilitySchedulingResources(
    IReadOnlyList<Guid> DoctorIds, IReadOnlyList<Guid> NurseIds, IReadOnlyList<Guid> RoomIds);

public sealed record OccupiedSchedulingInterval(
    Guid PatientId, Guid? DoctorId, Guid? NurseId, Guid? RoomId, AppointmentSchedule Interval);
