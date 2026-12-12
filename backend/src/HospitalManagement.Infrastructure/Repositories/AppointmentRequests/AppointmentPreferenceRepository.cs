using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Repositories.AppointmentRequests;

internal sealed class AppointmentPreferenceRepository(HospitalManagementDbContext dbContext)
    : IAppointmentPreferenceRepository
{
    public async Task<AppointmentRequestPreferenceOptions> GetOptionsAsync(CancellationToken cancellationToken)
    {
        var doctors = await dbContext.Doctors.AsNoTracking()
            .OrderBy(doctor => doctor.LastName).ThenBy(doctor => doctor.FirstName).ThenBy(doctor => doctor.Id)
            .Select(doctor => new AppointmentPreferenceOption(doctor.Id, doctor.FirstName + " " + doctor.LastName))
            .ToListAsync(cancellationToken);

        var facilities = await dbContext.Facilities.AsNoTracking()
            .OrderBy(facility => facility.Name).ThenBy(facility => facility.Id)
            .Select(facility => new AppointmentPreferenceOption(facility.Id, facility.Name))
            .ToListAsync(cancellationToken);

        return new(doctors, facilities);
    }
}
