using HospitalManagement.Application.Features.Doctors.DTO.Responses;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface IDoctorAppointmentRepository
{
    Task<Guid?> FindDoctorIdAsync(Guid accountId, CancellationToken cancellationToken);

    Task<IReadOnlyList<DoctorAppointmentItem>> ListUpcomingAsync(
        Guid doctorId, DateTimeOffset earliestStart, int skip, int take, CancellationToken cancellationToken);
}
