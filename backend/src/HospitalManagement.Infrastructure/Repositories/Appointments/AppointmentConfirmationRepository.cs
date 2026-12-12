using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Domain.Appointments.Enums;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Repositories.Appointments;

internal sealed class AppointmentConfirmationRepository(HospitalManagementDbContext dbContext)
    : IAppointmentConfirmationRepository
{
    public Task<bool> HasConfirmedAppointmentAsync(Guid patientId, Guid requestId, CancellationToken cancellationToken) =>
        dbContext.Appointments.AnyAsync(appointment =>
            appointment.PatientId == patientId &&
            appointment.AppointmentRequestId == requestId &&
            appointment.Status == AppointmentStatus.Confirmed &&
            appointment.ConfirmedAt.HasValue, cancellationToken);
}
