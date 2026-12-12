namespace HospitalManagement.Infrastructure.ExternalServices.Triage;

internal sealed record PythonInferenceRequest(
    Guid RequestId, string ContractVersion, HospitalManagement.Domain.Triage.ValueObjects.TriageInputSnapshot Features);

internal sealed record PythonModelInfo(
    string? ModelId, string? ModelVersion, bool Loaded, string? ContractVersion, string? Target);

internal sealed record PythonInferenceResponse(
    Guid RequestId, double? UrgencyScore, string? ModelId, string? ModelVersion, string? InferenceStatus,
    double? LatencyMs);
