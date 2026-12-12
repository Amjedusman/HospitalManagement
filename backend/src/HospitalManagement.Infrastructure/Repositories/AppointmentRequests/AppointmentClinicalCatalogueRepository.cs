using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Infrastructure.Persistence.Context;
using HospitalManagement.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.Infrastructure.Repositories.AppointmentRequests;

internal sealed class AppointmentClinicalCatalogueRepository(HospitalManagementDbContext dbContext)
    : IAppointmentClinicalCatalogueRepository
{
    private const int PageSize = 25;

    public async Task<AppointmentCataloguePage> SearchAsync(
        ClinicalCatalogueCategory category, string search, int page, CancellationToken cancellationToken)
    {
        var query = dbContext.Set<AppointmentClinicalCatalogueItem>().AsNoTracking()
            .Where(item => item.Category == category && item.IsActive);
        if (search.Length > 0)
        {
            var pattern = "%" + search.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
            query = query.Where(item => EF.Functions.ILike(item.DisplayName, pattern, "\\") ||
                EF.Functions.ILike(item.CanonicalName, pattern, "\\"));
        }

        var candidates = await query.OrderBy(item => item.SortOrder).ThenBy(item => item.DisplayName)
            .ThenBy(item => item.Id).Skip((page - 1) * PageSize).Take(PageSize + 1)
            .Select(item => new AppointmentCatalogueOption(item.Id, item.DisplayName, item.Description))
            .ToListAsync(cancellationToken);

        return new(candidates.Take(PageSize).ToArray(), page, candidates.Count > PageSize);
    }

    public async Task<IReadOnlyDictionary<Guid, ClinicalCatalogueEntry>> FindByIdsAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0) return new Dictionary<Guid, ClinicalCatalogueEntry>();

        var selectedIds = ids.ToArray();
        var items = await dbContext.Set<AppointmentClinicalCatalogueItem>().AsNoTracking()
            .Where(item => selectedIds.Contains(item.Id))
            .Select(item => new { item.Id, item.Category, item.CanonicalName, item.DisplayName, item.IsActive })
            .ToListAsync(cancellationToken);

        return items.ToDictionary(item => item.Id, item => new ClinicalCatalogueEntry(
            item.Category, new ClinicalOptionSnapshot(item.Id, item.CanonicalName, item.DisplayName), item.IsActive));
    }
}
