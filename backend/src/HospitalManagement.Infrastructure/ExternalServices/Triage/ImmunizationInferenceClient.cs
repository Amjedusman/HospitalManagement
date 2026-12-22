using HospitalManagement.Application.Features.Triage.DTO.Requests;
using HospitalManagement.Application.Features.Triage.DTO.Responses;
using HospitalManagement.Application.Features.Triage.Interfaces;

namespace HospitalManagement.Infrastructure.ExternalServices.Triage;

internal sealed class ImmunizationInferenceClient(TimeProvider clock) : IClinicalInferenceClient
{
    private static readonly InferencePrediction PredictionTemplate =
        new("synthetic-immunization-utc-minute", "1.0.0", Score: 0, LatencyMs: 0);

    private static readonly InferenceResult ResultTemplate =
        new(PredictionTemplate, FailureCode: null);

    public Task<InferenceResult> PredictAsync(InferenceRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var prediction = PredictionTemplate with { Score = clock.GetUtcNow().Minute };
        return Task.FromResult(ResultTemplate with { Prediction = prediction });
    }
}
