namespace HospitalManagement.Application.Features.Triage;

public sealed class TriageOptions
{
    public bool Enabled { get; set; }
    public bool SyntheticFixture { get; set; }
    public string? EmergencyPolicyVersion { get; set; }
    public string? EmergencyGuidance { get; set; }
    public string? ModelCompatibilityEvidence { get; set; }
    public string? ModelId { get; set; }
    public string? ModelVersion { get; set; }
    public EmergencyCatalogueRule[] EmergencyRules { get; set; } = [];
}

public sealed record EmergencyCatalogueRule(Guid CatalogueId, string RuleId);
