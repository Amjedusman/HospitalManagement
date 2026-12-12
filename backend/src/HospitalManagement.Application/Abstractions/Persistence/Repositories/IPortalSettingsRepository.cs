using HospitalManagement.Domain.PortalConfiguration.Aggregates;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface IPortalSettingsRepository
{
    Task<PortalSettings?> FindByIdAsync(Guid settingsId, CancellationToken cancellationToken);
}
