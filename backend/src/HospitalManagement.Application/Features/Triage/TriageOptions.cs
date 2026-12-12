using HospitalManagement.Domain.AppointmentRequests.Enums;

namespace HospitalManagement.Application.Features.Triage;

public sealed class TriageOptions
{
    public bool Enabled { get; set; }
    public bool SyntheticFixture { get; set; }
    public string? MappingVersion { get; set; }
    public string? EmergencyPolicyVersion { get; set; }
    public string? EmergencyGuidance { get; set; }
    public string? ModelCompatibilityEvidence { get; set; }
    public string? ModelId { get; set; }
    public string? ModelVersion { get; set; }
    public CatalogueModelMapping[] CatalogueMappings { get; set; } = [];
    public EmergencyCatalogueRule[] EmergencyRules { get; set; } = [];
    public Dictionary<VisitType, string> VisitTypes { get; set; } = [];
    public Dictionary<AllergyReportStatus, string> AllergyStatuses { get; set; } = [];
    public string[] ReviewedEmptyListFeatures { get; set; } = [];
}

public sealed record CatalogueModelMapping(ClinicalCatalogueCategory Category, Guid CatalogueId, string Code);
public sealed record EmergencyCatalogueRule(Guid CatalogueId, string RuleId);
