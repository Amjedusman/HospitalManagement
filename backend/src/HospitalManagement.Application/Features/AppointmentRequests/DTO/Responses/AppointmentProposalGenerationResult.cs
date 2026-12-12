namespace HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;

public enum ProposalGenerationOutcome
{
    Created,
    Reused,
    ExistingProposalPreserved,
    Ineligible,
    NoSuitableCandidate,
    ConfigurationInvalid,
    ValidationFailed,
    PersistenceFailed,
    Canceled
}

public sealed record AppointmentProposalGenerationResult(
    ProposalGenerationOutcome Outcome, string ReasonCode, DateTimeOffset? UpdatedAt = null);
