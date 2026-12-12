using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Application.Features.Scheduling.DTO.Responses;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.Appointments.Aggregates;
using HospitalManagement.Domain.Appointments.ValueObjects;
using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;
using HospitalManagement.Domain.HealthcareProfessionals.Nurses.Aggregates;
using HospitalManagement.Domain.Scheduling.Availability.Aggregates;
using HospitalManagement.Domain.Scheduling.Availability.Enums;
using HospitalManagement.Domain.Scheduling.Facilities.Aggregates;
using HospitalManagement.Domain.Scheduling.Facilities.Entities;
using HospitalManagement.Domain.Scheduling.Facilities.ValueObjects;
using HospitalManagement.Domain.Scheduling.Rooms.Aggregates;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface ISchedulingRepository
{
    Task AcquireReservationLocksAsync(
        SchedulingResources resources, AppointmentSchedule interval, CancellationToken cancellationToken);
    void StageAppointment(Appointment appointment);

    Task<bool> PatientExistsAsync(Guid patientId, CancellationToken cancellationToken);
    Task<Doctor?> FindDoctorAsync(Guid doctorId, CancellationToken cancellationToken);
    Task<Nurse?> FindNurseAsync(Guid nurseId, CancellationToken cancellationToken);
    Task<Room?> FindRoomAsync(Guid roomId, CancellationToken cancellationToken);
    Task<bool> HasDoctorAssignmentAsync(Guid facilityId, Guid doctorId, CancellationToken cancellationToken);
    Task<bool> HasNurseAssignmentAsync(Guid facilityId, Guid nurseId, CancellationToken cancellationToken);
    Task<FacilityOperatingSchedule?> ReadFacilityScheduleAsync(
        Guid facilityId, DateOnly firstDate, DateOnly lastDate, CancellationToken cancellationToken);
    Task<IReadOnlyList<Availability>> ReadAvailabilityAsync(
        Guid facilityId, AvailabilityResourceType resourceType, Guid resourceId,
        AppointmentSchedule interval, CancellationToken cancellationToken);
    Task<bool> HasAppointmentConflictAsync(
        SchedulingResources resources, AppointmentSchedule interval, CancellationToken cancellationToken,
        bool atSelectedFacilityOnly = false);
    Task<IReadOnlyList<Guid>> FindFacilitiesForVisitAsync(VisitType visitType, CancellationToken cancellationToken);
    Task<FacilitySchedulingResources> FindFacilityResourcesAsync(
        Guid facilityId, bool needsNurse, bool needsRoom, CancellationToken cancellationToken);
    Task<IReadOnlyList<OccupiedSchedulingInterval>> ReadOccupiedIntervalsAsync(
        Guid patientId, FacilitySchedulingResources resources, AppointmentSchedule interval, CancellationToken cancellationToken);

    Task AcquireProvisioningLocksAsync(IReadOnlyList<Guid> facilityIds,
        IReadOnlyList<(AvailabilityResourceType Type, Guid Id)> resources, CancellationToken cancellationToken);
    Task<Facility?> FindFacilityForProvisioningAsync(Guid facilityId, CancellationToken cancellationToken);
    Task<FacilityOperatingHoursOverride?> ReadOverrideAsync(Guid facilityId, DateOnly date, CancellationToken cancellationToken);
    Task<IReadOnlyList<AppointmentSchedule>> ReadActiveFacilityAppointmentsAsync(
        Guid facilityId, DateTimeOffset now, CancellationToken cancellationToken);
    void AddWeeklyPolicy(Facility facility, FacilityOperatingSchedule policy);
    void AddOverride(Guid facilityId, FacilityOperatingHoursOverride dateOverride);
    void AddDoctorAssignment(DoctorFacilityAssignment assignment);
    void AddNurseAssignment(NurseFacilityAssignment assignment);
    void AddAvailability(Availability availability);
}
