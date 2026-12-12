using HospitalManagement.Domain.Triage.ValueObjects;

namespace HospitalManagement.Application.Features.Triage.DTO.Requests;

public sealed record InferenceRequest(
    Guid RequestId, string ContractVersion, TriageInputSnapshot Features, string ExpectedModelId, string ExpectedModelVersion);
