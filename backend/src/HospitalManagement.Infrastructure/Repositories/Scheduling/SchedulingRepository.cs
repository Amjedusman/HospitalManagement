using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Application.Features.Scheduling.DTO.Responses;
using HospitalManagement.Domain.Appointments.Aggregates;
using HospitalManagement.Domain.Appointments.Enums;
using HospitalManagement.Domain.Appointments.ValueObjects;
using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;
using HospitalManagement.Domain.HealthcareProfessionals.Nurses.Aggregates;
using HospitalManagement.Domain.Scheduling.Availability.Aggregates;
using HospitalManagement.Domain.Scheduling.Availability.Enums;
using HospitalManagement.Domain.Scheduling.Facilities.Aggregates;
using HospitalManagement.Domain.Scheduling.Facilities.Entities;
using HospitalManagement.Domain.Scheduling.Rooms.Aggregates;
using HospitalManagement.Domain.Scheduling.Rooms.Enums;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Repositories.Scheduling;

internal sealed class SchedulingRepository(HospitalManagementDbContext db) : ISchedulingRepository
{
    public async Task AcquireReservationLocksAsync(
        SchedulingResources resources, AppointmentSchedule interval, CancellationToken cancellationToken)
    {
        db.BeginGuardedSchedulingWrite(resources, interval);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""SELECT "Id" FROM "Facilities" WHERE "Id" = {resources.FacilityId} FOR SHARE""", cancellationToken);

        var keys = new List<(int First, int Second)>
        {
            LockKey("patient", resources.PatientId)
        };
        if (resources.DoctorId is { } doctorId) keys.Add(LockKey("doctor", doctorId));
        if (resources.NurseId is { } nurseId)
        {
            keys.Add(LockKey("nurse", nurseId));
        }

        if (resources.RoomId is { } roomId)
        {
            keys.Add(LockKey("room", roomId));
        }

        await AcquireResourceLocksAsync(keys, cancellationToken);
        db.MarkSchedulingLocksAcquired();
    }

    public void StageAppointment(Appointment appointment) => db.StageSchedulingAppointment(appointment);

    public Task<bool> FacilityExistsAsync(Guid facilityId, CancellationToken cancellationToken) =>
        db.Facilities.AnyAsync(facility => facility.Id == facilityId, cancellationToken);

    public async Task AcquireProposalLocksAsync(Guid facilityId, IReadOnlyList<SchedulingResources> resources,
        CancellationToken cancellationToken)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Proposal locking requires an active transaction.");

        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""SELECT "Id" FROM "Facilities" WHERE "Id" = {facilityId} FOR SHARE""", cancellationToken);
        var keys = new List<(int First, int Second)>();
        foreach (var resource in resources)
        {
            keys.Add(LockKey("patient", resource.PatientId));
            if (resource.DoctorId is { } doctorId) keys.Add(LockKey("doctor", doctorId));
            if (resource.NurseId is { } nurseId) keys.Add(LockKey("nurse", nurseId));
            if (resource.RoomId is { } roomId) keys.Add(LockKey("room", roomId));
        }

        await AcquireResourceLocksAsync(keys, cancellationToken);
    }

    public Task AcquireCancellationLocksAsync(SchedulingResources resources, CancellationToken cancellationToken) =>
        AcquireProposalLocksAsync(resources.FacilityId, [resources], cancellationToken);

    public async Task ReleaseBookedAvailabilityAsync(Guid appointmentId, SchedulingResources resources,
        AppointmentSchedule protectedSchedule, CancellationToken cancellationToken)
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Availability release requires an active transaction.");

        var start = protectedSchedule.Start.ToUniversalTime();
        var end = protectedSchedule.End.ToUniversalTime();
        var periods = await db.Availability.AsTracking().Where(row =>
            row.BookedAppointmentId == appointmentId && row.Status == AvailabilityStatus.Booked &&
            row.FacilityId == resources.FacilityId && row.Start >= start && row.End <= end &&
            ((resources.DoctorId.HasValue && row.ResourceType == AvailabilityResourceType.Doctor && row.ResourceId == resources.DoctorId) ||
             (resources.NurseId.HasValue && row.ResourceType == AvailabilityResourceType.Nurse && row.ResourceId == resources.NurseId) ||
             (resources.RoomId.HasValue && row.ResourceType == AvailabilityResourceType.Room && row.ResourceId == resources.RoomId)))
            .ToListAsync(cancellationToken);
        foreach (var period in periods)
            period.Release();
    }

    public async Task BookAvailabilityAsync(IReadOnlyList<Guid> availabilityIds, Guid appointmentId,
        CancellationToken cancellationToken)
    {
        var ids = availabilityIds.ToArray();
        var periods = await db.Availability.Where(row => ids.Contains(row.Id)).ToListAsync(cancellationToken);
        if (periods.Count != ids.Length)
            throw new InvalidOperationException("Validated availability was not found.");

        foreach (var period in periods) period.Book(appointmentId);
        db.BindBookedAvailability(periods, appointmentId);
    }

    public async Task<IReadOnlyList<FacilityDoctor>> ListFacilityDoctorsAsync(Guid facilityId, CancellationToken cancellationToken) =>
        await AssignedDoctors(facilityId, null).OrderBy(row => row.LastName).ThenBy(row => row.FirstName).ThenBy(row => row.Id)
            .Select(row => new FacilityDoctor(row.Id, row.FirstName, row.LastName, row.Department)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<FacilityNurse>> ListFacilityNursesAsync(Guid facilityId, CancellationToken cancellationToken) =>
        await (from assignment in db.Set<NurseFacilityAssignment>()
               join nurse in db.Nurses on assignment.NurseId equals nurse.Id
               where assignment.FacilityId == facilityId
               orderby nurse.LastName, nurse.FirstName, nurse.Id
               select new FacilityNurse(nurse.Id, nurse.FirstName, nurse.LastName)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<FacilityRoom>> ListFacilityRoomsAsync(Guid facilityId, CancellationToken cancellationToken) =>
        await db.Rooms.Where(room => room.FacilityId == facilityId).OrderBy(room => room.Name).ThenBy(room => room.Id)
            .Select(room => new FacilityRoom(room.Id, room.Name, room.RoomType, room.Capacity, room.IsActive))
            .ToListAsync(cancellationToken);

    public Task<bool> PatientExistsAsync(Guid patientId, CancellationToken cancellationToken) =>
        db.Patients.AnyAsync(patient => patient.Id == patientId, cancellationToken);

    public Task<Doctor?> FindDoctorAsync(Guid doctorId, CancellationToken cancellationToken, bool activeOnly = false) =>
        db.Doctors.AsNoTracking().SingleOrDefaultAsync(doctor => doctor.Id == doctorId &&
            (!activeOnly || db.UserAccounts.Any(account => account.Id == doctor.UserAccountId && account.IsActive)), cancellationToken);

    public Task<Nurse?> FindNurseAsync(Guid nurseId, CancellationToken cancellationToken, bool activeOnly = false) =>
        db.Nurses.AsNoTracking().SingleOrDefaultAsync(nurse => nurse.Id == nurseId &&
            (!activeOnly || db.UserAccounts.Any(account => account.Id == nurse.UserAccountId && account.IsActive)), cancellationToken);

    public Task<Room?> FindRoomAsync(Guid roomId, CancellationToken cancellationToken) =>
        db.Rooms.AsNoTracking().SingleOrDefaultAsync(room => room.Id == roomId, cancellationToken);

    public Task<bool> HasDoctorAssignmentAsync(Guid facilityId, Guid doctorId, CancellationToken cancellationToken) =>
        db.Set<DoctorFacilityAssignment>().AnyAsync(
            item => item.FacilityId == facilityId && item.DoctorId == doctorId, cancellationToken);

    public Task<bool> HasNurseAssignmentAsync(Guid facilityId, Guid nurseId, CancellationToken cancellationToken) =>
        db.Set<NurseFacilityAssignment>().AnyAsync(
            item => item.FacilityId == facilityId && item.NurseId == nurseId, cancellationToken);

    public async Task<IReadOnlyList<Availability>> ReadAvailabilityAsync(
        Guid facilityId, AvailabilityResourceType resourceType, Guid resourceId,
        AppointmentSchedule interval, CancellationToken cancellationToken)
    {
        var start = interval.Start.ToUniversalTime();
        var end = interval.End.ToUniversalTime();
        return await db.Availability.AsNoTracking().Where(row => row.ResourceType == resourceType && row.ResourceId == resourceId &&
                row.Start < end && start < row.End &&
                ((resourceType == AvailabilityResourceType.Room && row.FacilityId == null) || row.FacilityId == facilityId ||
                 row.Status == AvailabilityStatus.Booked ||
                 (row.Status == AvailabilityStatus.Blocked && row.FacilityId == null)))
            .OrderBy(row => row.Start).ThenBy(row => row.Id).ToListAsync(cancellationToken);
    }

    public Task<bool> HasAppointmentConflictAsync(
        SchedulingResources resources, AppointmentSchedule interval, CancellationToken cancellationToken,
        bool atSelectedFacilityOnly = false)
    {
        var hasPatient = resources.PatientId != Guid.Empty;
        var hasDoctor = resources.DoctorId.HasValue;
        var hasNurse = resources.NurseId.HasValue;
        var hasRoom = resources.RoomId.HasValue;
        return OverlappingAppointments(interval).AnyAsync(appointment =>
            (!atSelectedFacilityOnly || appointment.FacilityId == resources.FacilityId) &&
            ((hasPatient && appointment.PatientId == resources.PatientId) ||
             (hasDoctor && appointment.DoctorId == resources.DoctorId) ||
             (hasNurse && appointment.NurseId == resources.NurseId) ||
             (hasRoom && appointment.RoomId == resources.RoomId)), cancellationToken);
    }

    public async Task<IReadOnlyList<FacilityOption>> ListFacilitiesAsync(CancellationToken cancellationToken) =>
        await db.Facilities.AsNoTracking()
            .OrderBy(facility => facility.Name).ThenBy(facility => facility.Id)
            .Select(facility => new FacilityOption(facility.Id, facility.Name, facility.Address.City, facility.Address.Country)).ToListAsync(cancellationToken);

    public async Task<FacilitySchedulingResources> FindFacilityResourcesAsync(
        Guid facilityId, bool needsNurse, bool needsRoom, CancellationToken cancellationToken,
        string? doctorDepartment = null, bool needsDoctor = true, RoomType? roomType = null)
    {
        List<Guid> doctors = needsDoctor
            ? await AssignedDoctors(facilityId, doctorDepartment)
                .OrderBy(doctor => doctor.Id).Select(doctor => doctor.Id).ToListAsync(cancellationToken)
            : [];
        List<Guid> nurses = needsNurse
            ? await db.Set<NurseFacilityAssignment>().Where(row => row.FacilityId == facilityId)
                .OrderBy(row => row.NurseId).Select(row => row.NurseId).ToListAsync(cancellationToken)
            : [];
        List<Guid> rooms = needsRoom
            ? await db.Rooms.Where(row => row.FacilityId == facilityId && row.IsActive &&
                (roomType == null || row.RoomType == roomType))
                .OrderBy(row => row.Id).Select(row => row.Id).ToListAsync(cancellationToken)
            : [];
        return new(doctors, nurses, rooms);
    }

    private IQueryable<Doctor> AssignedDoctors(Guid facilityId, string? department)
    {
        var normalized = department?.ToUpperInvariant();
        return from assignment in db.Set<DoctorFacilityAssignment>()
               join doctor in db.Doctors.AsNoTracking() on assignment.DoctorId equals doctor.Id
               where assignment.FacilityId == facilityId &&
                     (normalized == null || doctor.Department.Trim().ToUpper() == normalized)
               select doctor;
    }

    public async Task<IReadOnlyList<OccupiedSchedulingInterval>> ReadOccupiedIntervalsAsync(
        Guid patientId, FacilitySchedulingResources resources, AppointmentSchedule interval, CancellationToken cancellationToken)
    {
        var doctors = resources.DoctorIds.ToArray();
        var nurses = resources.NurseIds.ToArray();
        var rooms = resources.RoomIds.ToArray();
        return await OverlappingAppointments(interval)
            .Where(item => item.PatientId == patientId || (item.DoctorId.HasValue && doctors.Contains(item.DoctorId.Value)) ||
                (item.NurseId.HasValue && nurses.Contains(item.NurseId.Value)) ||
                (item.RoomId.HasValue && rooms.Contains(item.RoomId.Value)))
            .Select(item => new OccupiedSchedulingInterval(
                item.PatientId, item.DoctorId, item.NurseId, item.RoomId, item.Schedule))
            .ToListAsync(cancellationToken);
    }

    public async Task AcquireProvisioningLocksAsync(IReadOnlyList<Guid> facilityIds,
        IReadOnlyList<(AvailabilityResourceType Type, Guid Id)> resources, CancellationToken cancellationToken)
    {
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("Schedule provisioning requires an active transaction.");
        }

        foreach (var facilityId in facilityIds.Distinct().Order())
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""SELECT "Id" FROM "Facilities" WHERE "Id" = {facilityId} FOR UPDATE""", cancellationToken);
        }

        await AcquireResourceLocksAsync(
            resources.Select(resource => LockKey(resource.Type.ToString().ToLowerInvariant(), resource.Id)), cancellationToken);
    }

    public Task<Facility?> FindFacilityForProvisioningAsync(Guid facilityId, CancellationToken cancellationToken) =>
        db.Facilities.SingleOrDefaultAsync(facility => facility.Id == facilityId, cancellationToken);

    public void AddDoctorAssignment(DoctorFacilityAssignment assignment) => db.Add(assignment);
    public void AddNurseAssignment(NurseFacilityAssignment assignment) => db.Add(assignment);
    public void AddAvailability(Availability availability) => db.Add(availability);

    private IQueryable<Appointment> ActiveAppointments() => db.Appointments.AsNoTracking().Where(
        item => item.Status == AppointmentStatus.Scheduled || item.Status == AppointmentStatus.Confirmed);

    private IQueryable<Appointment> OverlappingAppointments(AppointmentSchedule interval)
    {
        var start = interval.Start.ToUniversalTime();
        var end = interval.End.ToUniversalTime();
        return ActiveAppointments().Where(item => item.Schedule.Start < end && start < item.Schedule.End);
    }

    private static (int First, int Second) LockKey(string type, Guid id)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"scheduling:{type}:{id:D}"));
        return (BinaryPrimitives.ReadInt32BigEndian(hash), BinaryPrimitives.ReadInt32BigEndian(hash.AsSpan(4)));
    }

    private async Task AcquireResourceLocksAsync(IEnumerable<(int First, int Second)> keys, CancellationToken cancellationToken)
    {
        // PostgreSQL keeps these two-int keys separate from the existing one-bigint request locks.
        foreach (var (first, second) in keys.Distinct().OrderBy(key => key.First).ThenBy(key => key.Second))
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock({first}, {second})", cancellationToken);
        }
    }
}
