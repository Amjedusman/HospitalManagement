using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;

namespace HospitalManagement.Application.Abstractions.Persistence.Repositories;

public interface IAppointmentClinicalCatalogueRepository
{
    Task<AppointmentCataloguePage> SearchAsync(
        ClinicalCatalogueCategory category, string search, int page, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, ClinicalCatalogueEntry>> FindByIdsAsync(
        IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
}

public sealed record ClinicalCatalogueEntry(
    ClinicalCatalogueCategory Category, ClinicalOptionSnapshot Snapshot, bool IsActive);
