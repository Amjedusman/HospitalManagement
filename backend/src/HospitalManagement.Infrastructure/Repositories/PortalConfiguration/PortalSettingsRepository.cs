using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Domain.PortalConfiguration.Aggregates;
using HospitalManagement.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Repositories.PortalConfiguration;

internal sealed class PortalSettingsRepository(HospitalManagementDbContext dbContext) : IPortalSettingsRepository
{
    public Task<PortalSettings?> FindByIdAsync(Guid settingsId, CancellationToken cancellationToken) =>
        dbContext.PortalSettings.AsNoTracking()
            .SingleOrDefaultAsync(settings => settings.Id == settingsId, cancellationToken);
}
