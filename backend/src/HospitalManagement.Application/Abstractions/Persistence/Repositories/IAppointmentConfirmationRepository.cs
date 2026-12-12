namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface IAppointmentConfirmationRepository
{
    Task<bool> HasConfirmedAppointmentAsync(Guid patientId, Guid requestId, CancellationToken cancellationToken);
}
