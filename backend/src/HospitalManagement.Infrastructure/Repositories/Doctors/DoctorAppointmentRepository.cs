using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.Doctors.DTO.Responses;
using HospitalManagement.Domain.Appointments.Enums;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Repositories.Doctors;

internal sealed class DoctorAppointmentRepository(HospitalManagementDbContext db) : IDoctorAppointmentRepository
{
    public Task<Guid?> FindDoctorIdAsync(Guid accountId, CancellationToken cancellationToken) =>
        db.Doctors.AsNoTracking().Where(doctor => doctor.UserAccountId == accountId)
            .Select(doctor => (Guid?)doctor.Id).SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<DoctorAppointmentItem>> ListUpcomingAsync(
        Guid doctorId, DateTimeOffset earliestStart, int skip, int take, CancellationToken cancellationToken)
    {
        var query =
            from appointment in db.Appointments.AsNoTracking()
            where appointment.DoctorId == doctorId && appointment.AppointmentRequestId != null &&
                  appointment.Status == AppointmentStatus.Confirmed && appointment.Schedule.Start >= earliestStart
            join patient in db.Patients on appointment.PatientId equals patient.Id
            join facility in db.Facilities on appointment.FacilityId equals facility.Id
            join room in db.Rooms on appointment.RoomId equals (Guid?)room.Id into rooms
            from room in rooms.DefaultIfEmpty()
            orderby appointment.Schedule.Start, appointment.Id
            select new
            {
                appointment.Id,
                patient.Demographics.FirstName,
                patient.Demographics.LastName,
                appointment.VisitType,
                appointment.Schedule.Start,
                appointment.Schedule.End,
                Facility = facility.Name,
                Room = room == null ? null : room.Name,
                facility.TimeZoneId
            };

        var rows = await query.Skip(skip).Take(take).ToListAsync(cancellationToken);
        return rows.Select(row => new DoctorAppointmentItem(
            row.Id, row.FirstName + " " + row.LastName, row.VisitType?.ToString(), row.Start, row.End,
            row.Facility, row.Room, row.TimeZoneId)).ToArray();
    }
}
