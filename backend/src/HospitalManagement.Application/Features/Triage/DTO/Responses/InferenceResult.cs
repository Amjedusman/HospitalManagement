namespace HospitalManagement.Application.Features.Triage.DTO.Responses;

public sealed record InferencePrediction(string ModelId, string ModelVersion, double Score, double LatencyMs);

public sealed record InferenceResult(
    InferencePrediction? Prediction, string? FailureCode, bool Retryable = false, bool RequestSent = false);
