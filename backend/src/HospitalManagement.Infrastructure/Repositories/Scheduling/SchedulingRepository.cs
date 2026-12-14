using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Application.Features.Scheduling.DTO.Responses;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.Appointments.Aggregates;
using HospitalManagement.Domain.Appointments.Enums;
using HospitalManagement.Domain.Appointments.ValueObjects;
using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;
using HospitalManagement.Domain.HealthcareProfessionals.Nurses.Aggregates;
using HospitalManagement.Domain.Scheduling.Availability.Aggregates;
using HospitalManagement.Domain.Scheduling.Availability.Enums;
using HospitalManagement.Domain.Scheduling.Facilities.Aggregates;
using HospitalManagement.Domain.Scheduling.Facilities.Entities;
using HospitalManagement.Domain.Scheduling.Facilities.ValueObjects;
using HospitalManagement.Domain.Scheduling.Rooms.Aggregates;
using HospitalManagement.Infrastructure.Persistence.Context;
using HospitalManagement.Infrastructure.Persistence.Entities;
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
            LockKey("patient", resources.PatientId),
            LockKey("doctor", resources.DoctorId)
        };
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

    public Task<bool> PatientExistsAsync(Guid patientId, CancellationToken cancellationToken) =>
        db.Patients.AnyAsync(patient => patient.Id == patientId, cancellationToken);

    public Task<Doctor?> FindDoctorAsync(Guid doctorId, CancellationToken cancellationToken) =>
        db.Doctors.AsNoTracking().SingleOrDefaultAsync(doctor => doctor.Id == doctorId, cancellationToken);

    public Task<Nurse?> FindNurseAsync(Guid nurseId, CancellationToken cancellationToken) =>
        db.Nurses.AsNoTracking().SingleOrDefaultAsync(nurse => nurse.Id == nurseId, cancellationToken);

    public Task<Room?> FindRoomAsync(Guid roomId, CancellationToken cancellationToken) =>
        db.Rooms.AsNoTracking().SingleOrDefaultAsync(room => room.Id == roomId, cancellationToken);

    public Task<bool> HasDoctorAssignmentAsync(Guid facilityId, Guid doctorId, CancellationToken cancellationToken) =>
        db.Set<DoctorFacilityAssignment>().AnyAsync(
            item => item.FacilityId == facilityId && item.DoctorId == doctorId, cancellationToken);

    public Task<bool> HasNurseAssignmentAsync(Guid facilityId, Guid nurseId, CancellationToken cancellationToken) =>
        db.Set<NurseFacilityAssignment>().AnyAsync(
            item => item.FacilityId == facilityId && item.NurseId == nurseId, cancellationToken);

    public async Task<FacilityOperatingSchedule?> ReadFacilityScheduleAsync(
        Guid facilityId, DateOnly firstDate, DateOnly lastDate, CancellationToken cancellationToken)
    {
        var zone = await db.Facilities.Where(item => item.Id == facilityId)
            .Select(item => item.TimeZoneId).SingleOrDefaultAsync(cancellationToken);
        if (zone is null)
        {
            return null;
        }

        var weekly = await db.Set<FacilityWeeklyHoursRow>().AsNoTracking()
            .Where(row => row.FacilityId == facilityId).ToListAsync(cancellationToken);
        var types = await db.Set<FacilityVisitTypeRow>().Where(row => row.FacilityId == facilityId)
            .Select(row => row.VisitType).ToListAsync(cancellationToken);
        var overrides = await ReadOverridesAsync(facilityId, firstDate, lastDate, cancellationToken);
        return new FacilityOperatingSchedule(zone,
            weekly.Select(row => (row.Day, new LocalOperatingInterval(row.StartMinute, row.EndMinute))), types, overrides);
    }

    public async Task<IReadOnlyList<Availability>> ReadAvailabilityAsync(
        Guid facilityId, AvailabilityResourceType resourceType, Guid resourceId,
        AppointmentSchedule interval, CancellationToken cancellationToken)
    {
        var start = interval.Start.ToUniversalTime();
        var end = interval.End.ToUniversalTime();
        return await db.Availability.AsNoTracking().Where(row => row.ResourceType == resourceType && row.ResourceId == resourceId &&
                row.Start < end && start < row.End &&
                (resourceType == AvailabilityResourceType.Room || row.FacilityId == facilityId ||
                 row.Status == AvailabilityStatus.Booked ||
                 (row.Status == AvailabilityStatus.Blocked && row.FacilityId == null)))
            .OrderBy(row => row.Start).ThenBy(row => row.Id).ToListAsync(cancellationToken);
    }

    public Task<bool> HasAppointmentConflictAsync(
        SchedulingResources resources, AppointmentSchedule interval, CancellationToken cancellationToken,
        bool atSelectedFacilityOnly = false)
    {
        var hasPatient = resources.PatientId != Guid.Empty;
        var hasDoctor = resources.DoctorId != Guid.Empty;
        var hasNurse = resources.NurseId.HasValue;
        var hasRoom = resources.RoomId.HasValue;
        return OverlappingAppointments(interval).AnyAsync(appointment =>
            (!atSelectedFacilityOnly || appointment.FacilityId == resources.FacilityId) &&
            ((hasPatient && appointment.PatientId == resources.PatientId) ||
             (hasDoctor && appointment.DoctorId == resources.DoctorId) ||
             (hasNurse && appointment.NurseId == resources.NurseId) ||
             (hasRoom && appointment.RoomId == resources.RoomId)), cancellationToken);
    }

    public async Task<IReadOnlyList<FacilityOption>> ListProvisionedFacilitiesAsync(CancellationToken cancellationToken) =>
        await db.Facilities.AsNoTracking().Where(facility => facility.TimeZoneId != null)
            .OrderBy(facility => facility.Name).ThenBy(facility => facility.Id)
            .Select(facility => new FacilityOption(facility.Id, facility.Name)).ToListAsync(cancellationToken);

    public async Task<FacilitySchedulingResources> FindFacilityResourcesAsync(
        Guid facilityId, bool needsNurse, bool needsRoom, CancellationToken cancellationToken,
        string? doctorDepartment = null)
    {
        var doctors = await AssignedDoctors(facilityId, doctorDepartment)
            .OrderBy(doctor => doctor.Id).Select(doctor => doctor.Id).ToListAsync(cancellationToken);
        List<Guid> nurses = needsNurse
            ? await db.Set<NurseFacilityAssignment>().Where(row => row.FacilityId == facilityId)
                .OrderBy(row => row.NurseId).Select(row => row.NurseId).ToListAsync(cancellationToken)
            : [];
        List<Guid> rooms = needsRoom
            ? await db.Rooms.Where(row => row.FacilityId == facilityId && row.IsActive)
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
            .Where(item => item.PatientId == patientId || doctors.Contains(item.DoctorId) ||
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

    public async Task<FacilityOperatingHoursOverride?> ReadOverrideAsync(
        Guid facilityId, DateOnly date, CancellationToken cancellationToken) =>
        (await ReadOverridesAsync(facilityId, date, date, cancellationToken)).SingleOrDefault();

    public async Task<IReadOnlyList<AppointmentSchedule>> ReadActiveFacilityAppointmentsAsync(
        Guid facilityId, DateTimeOffset now, CancellationToken cancellationToken) =>
        await ActiveAppointments().Where(item => item.FacilityId == facilityId && item.Schedule.End > now)
            .Select(item => item.Schedule).ToListAsync(cancellationToken);

    public void AddWeeklyPolicy(Facility facility, FacilityOperatingSchedule policy)
    {
        facility.ConfigureOperatingSchedule(policy);
        db.AddRange(policy.WeeklyHours.Select(entry =>
            new FacilityWeeklyHoursRow(facility.Id, entry.Day, entry.Interval.StartMinute, entry.Interval.EndMinute)));
        db.AddRange(policy.SupportedVisitTypes.Select(type => new FacilityVisitTypeRow(facility.Id, type)));
    }

    public void AddOverride(Guid facilityId, FacilityOperatingHoursOverride dateOverride)
    {
        db.Add(new FacilityOverrideRow(facilityId, dateOverride.Date));
        db.AddRange(dateOverride.Intervals.Select(interval =>
            new FacilityOverrideHoursRow(facilityId, dateOverride.Date, interval.StartMinute, interval.EndMinute)));
    }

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

    private async Task<IReadOnlyList<FacilityOperatingHoursOverride>> ReadOverridesAsync(
        Guid facilityId, DateOnly firstDate, DateOnly lastDate, CancellationToken cancellationToken)
    {
        var dates = await db.Set<FacilityOverrideRow>()
            .Where(row => row.FacilityId == facilityId && row.Date >= firstDate && row.Date <= lastDate)
            .Select(row => row.Date).ToListAsync(cancellationToken);
        if (dates.Count == 0)
        {
            return [];
        }

        var hours = await db.Set<FacilityOverrideHoursRow>().AsNoTracking()
            .Where(row => row.FacilityId == facilityId && row.Date >= firstDate && row.Date <= lastDate)
            .ToListAsync(cancellationToken);
        var byDate = hours.ToLookup(row => row.Date);
        return dates.Select(date => new FacilityOperatingHoursOverride(date,
            byDate[date].Select(row => new LocalOperatingInterval(row.StartMinute, row.EndMinute)))).ToArray();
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
