using HospitalManagement.Domain.AppointmentRequests.Aggregates;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface IAppointmentRequestRepository
{
    void Add(AppointmentRequest request);
    Task<IReadOnlyList<AppointmentRequest>> ListPendingProposalsAsync(Guid facilityId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AppointmentRequest>> ListOwnedAsync(Guid patientId, CancellationToken cancellationToken);

    Task<AppointmentRequest?> FindOwnedAsync(Guid patientId, Guid requestId, CancellationToken cancellationToken);

    Task<uint?> FindOwnedVersionAsync(Guid patientId, Guid requestId, CancellationToken cancellationToken);

    // Requires an active Unit of Work transaction and returns a tracked aggregate.
    Task<AppointmentRequest?> FindOwnedForUpdateAsync(
        Guid patientId, Guid requestId, CancellationToken cancellationToken);
}
