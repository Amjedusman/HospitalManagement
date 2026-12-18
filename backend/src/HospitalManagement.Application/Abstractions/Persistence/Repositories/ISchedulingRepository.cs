using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Application.Features.Scheduling.DTO.Responses;
using HospitalManagement.Domain.Appointments.Aggregates;
using HospitalManagement.Domain.Appointments.ValueObjects;
using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;
using HospitalManagement.Domain.HealthcareProfessionals.Nurses.Aggregates;
using HospitalManagement.Domain.Scheduling.Availability.Aggregates;
using HospitalManagement.Domain.Scheduling.Availability.Enums;
using HospitalManagement.Domain.Scheduling.Facilities.Aggregates;
using HospitalManagement.Domain.Scheduling.Facilities.Entities;
using HospitalManagement.Domain.Scheduling.Rooms.Aggregates;
using HospitalManagement.Domain.Scheduling.Rooms.Enums;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface ISchedulingRepository
{
    Task AcquireReservationLocksAsync(
        SchedulingResources resources, AppointmentSchedule interval, CancellationToken cancellationToken);
    void StageAppointment(Appointment appointment);
    Task AcquireProposalLocksAsync(Guid facilityId, IReadOnlyList<SchedulingResources> resources, CancellationToken cancellationToken);
    Task AcquireCancellationLocksAsync(SchedulingResources resources, CancellationToken cancellationToken);
    Task ReleaseBookedAvailabilityAsync(Guid appointmentId, SchedulingResources resources, AppointmentSchedule protectedSchedule,
        CancellationToken cancellationToken);
    Task<bool> FacilityExistsAsync(Guid facilityId, CancellationToken cancellationToken);
    Task BookAvailabilityAsync(IReadOnlyList<Guid> availabilityIds, Guid appointmentId, CancellationToken cancellationToken);
    Task<IReadOnlyList<FacilityDoctor>> ListFacilityDoctorsAsync(Guid facilityId, CancellationToken cancellationToken);
    Task<IReadOnlyList<FacilityNurse>> ListFacilityNursesAsync(Guid facilityId, CancellationToken cancellationToken);
    Task<IReadOnlyList<FacilityRoom>> ListFacilityRoomsAsync(Guid facilityId, CancellationToken cancellationToken);

    Task<bool> PatientExistsAsync(Guid patientId, CancellationToken cancellationToken);
    Task<Doctor?> FindDoctorAsync(Guid doctorId, CancellationToken cancellationToken, bool activeOnly = false);
    Task<Nurse?> FindNurseAsync(Guid nurseId, CancellationToken cancellationToken, bool activeOnly = false);
    Task<Room?> FindRoomAsync(Guid roomId, CancellationToken cancellationToken);
    Task<bool> HasDoctorAssignmentAsync(Guid facilityId, Guid doctorId, CancellationToken cancellationToken);
    Task<bool> HasNurseAssignmentAsync(Guid facilityId, Guid nurseId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Availability>> ReadAvailabilityAsync(
        Guid facilityId, AvailabilityResourceType resourceType, Guid resourceId,
        AppointmentSchedule interval, CancellationToken cancellationToken);
    Task<bool> HasAppointmentConflictAsync(
        SchedulingResources resources, AppointmentSchedule interval, CancellationToken cancellationToken,
        bool atSelectedFacilityOnly = false);
    Task<IReadOnlyList<FacilityOption>> ListFacilitiesAsync(CancellationToken cancellationToken);
    Task<FacilitySchedulingResources> FindFacilityResourcesAsync(
        Guid facilityId, bool needsNurse, bool needsRoom, CancellationToken cancellationToken,
        string? doctorDepartment = null, bool needsDoctor = true, RoomType? roomType = null);
    Task<IReadOnlyList<OccupiedSchedulingInterval>> ReadOccupiedIntervalsAsync(
        Guid patientId, FacilitySchedulingResources resources, AppointmentSchedule interval, CancellationToken cancellationToken);

    Task AcquireProvisioningLocksAsync(IReadOnlyList<Guid> facilityIds,
        IReadOnlyList<(AvailabilityResourceType Type, Guid Id)> resources, CancellationToken cancellationToken);
    Task<Facility?> FindFacilityForProvisioningAsync(Guid facilityId, CancellationToken cancellationToken);
    void AddDoctorAssignment(DoctorFacilityAssignment assignment);
    void AddNurseAssignment(NurseFacilityAssignment assignment);
    void AddAvailability(Availability availability);
}
