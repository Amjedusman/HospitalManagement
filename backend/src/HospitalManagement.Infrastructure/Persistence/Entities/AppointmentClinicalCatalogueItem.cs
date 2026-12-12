using HospitalManagement.Domain.AppointmentRequests.Enums;

namespace HospitalManagement.Infrastructure.Persistence.Entities;

internal sealed class AppointmentClinicalCatalogueItem
{
    public Guid Id { get; private set; }
    public ClinicalCatalogueCategory Category { get; private set; }
    public string CanonicalName { get; private set; } = null!;
    public string NormalizedCanonicalName { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }
    public int SortOrder { get; private set; }
}
