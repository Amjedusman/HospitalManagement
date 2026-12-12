using HospitalManagement.Domain.Triage.Enums;

namespace HospitalManagement.Domain.Triage.ValueObjects;

public enum TriageAttemptOutcome { Decided, Blocked, Failed }
public enum TriageInferenceStatus { NotAttempted, Success, Failed }

public sealed record TriageInputSnapshot(
    int Age, IReadOnlyList<string> ReasonForVisitCode, IReadOnlyList<string> SymptomCodes,
    int SymptomDurationDays, IReadOnlyList<string> ChronicConditions, IReadOnlyList<string> CurrentMedications,
    IReadOnlyList<string> AllergyStatus, IReadOnlyList<string> Allergies, string VisitType);

public sealed record TriageAttempt(
    TriageAttemptOutcome Outcome, TriageInferenceStatus InferenceStatus, string Reason,
    string PolicyId, string PolicyVersion, string? MappingVersion, string? ContractVersion,
    Guid? CorrelationId, TriageInputSnapshot? Input, string? ModelId, string? ModelVersion,
    double? Score, double? LatencyMs, bool? EmergencyMatched, IReadOnlyList<string> MatchedRules,
    UrgencyBand? Band, string Explanation, IReadOnlyList<string> Factors, string? EmergencyGuidance,
    bool RequiresFreeTextReview, bool Retryable, string? EmergencyPolicyVersion,
    string? ModelCompatibilityEvidence, DateTimeOffset? EvaluatedAt = null);
