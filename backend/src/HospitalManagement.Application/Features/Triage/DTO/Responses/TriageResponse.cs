namespace HospitalManagement.Application.Features.Triage.DTO.Responses;

public enum TriageResponseOutcome { Current, Forbidden, NotFound, Ineligible }

public sealed record TriageResponse(
    TriageResponseOutcome Outcome, Guid RequestId, string? Status = null, string? Message = null,
    DateTimeOffset? UpdatedAt = null);
