using HospitalManagement.Application.Features.Triage.DTO.Requests;
using HospitalManagement.Application.Features.Triage.DTO.Responses;

namespace HospitalManagement.Application.Features.Triage.Interfaces;

public interface IClinicalInferenceClient
{
    Task<InferenceResult> PredictAsync(InferenceRequest request, CancellationToken cancellationToken);
}
