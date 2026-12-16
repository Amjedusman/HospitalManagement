using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;
using HospitalManagement.Domain.Scheduling.Facilities.Entities;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Repositories.AppointmentRequests;

internal sealed class AppointmentPreferenceRepository(HospitalManagementDbContext dbContext)
    : IAppointmentPreferenceRepository
{
    public Task<bool> FacilityExistsAsync(Guid facilityId, CancellationToken cancellationToken) =>
        dbContext.Facilities.AnyAsync(facility => facility.Id == facilityId, cancellationToken);

    public async Task<IReadOnlyList<AppointmentDoctorOption>> FindDoctorsAsync(
        Guid facilityId, string department, CancellationToken cancellationToken)
        => await MatchingDoctors(facilityId, department)
            .OrderBy(doctor => doctor.LastName).ThenBy(doctor => doctor.FirstName).ThenBy(doctor => doctor.Id)
            .Select(doctor => new AppointmentDoctorOption(doctor.Id, doctor.FirstName, doctor.LastName, doctor.Department))
            .ToListAsync(cancellationToken);

    public Task<bool> MatchesDoctorAsync(Guid facilityId, string department, Guid doctorId, CancellationToken cancellationToken) =>
        MatchingDoctors(facilityId, department).AnyAsync(doctor => doctor.Id == doctorId, cancellationToken);

    private IQueryable<Doctor> MatchingDoctors(Guid facilityId, string department)
    {
        var normalized = department.ToUpperInvariant();
        return from assignment in dbContext.Set<DoctorFacilityAssignment>()
               join doctor in dbContext.Doctors.AsNoTracking() on assignment.DoctorId equals doctor.Id
               join account in dbContext.UserAccounts on doctor.UserAccountId equals account.Id
               where account.IsActive && assignment.FacilityId == facilityId && doctor.Department.Trim().ToUpper() == normalized
               select doctor;
    }

    public Task<string?> FindDoctorNameAsync(Guid doctorId, CancellationToken cancellationToken) =>
        dbContext.Doctors.Where(doctor => doctor.Id == doctorId)
            .Select(doctor => doctor.FirstName + " " + doctor.LastName).SingleOrDefaultAsync(cancellationToken);

    public Task<string?> FindFacilityNameAsync(Guid facilityId, CancellationToken cancellationToken) =>
        dbContext.Facilities.Where(facility => facility.Id == facilityId)
            .Select(facility => facility.Name).SingleOrDefaultAsync(cancellationToken);
}
