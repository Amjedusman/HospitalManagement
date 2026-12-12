using HospitalManagement.Domain.Triage.Enums;
using HospitalManagement.Domain.Triage.Exceptions;
using HospitalManagement.Domain.Triage.ValueObjects;

namespace HospitalManagement.Domain.Triage.Entities;

/// <summary>
/// Append-only record of an evaluation or a decision.
/// </summary>
public sealed class TriageDecisionHistory
{
    public Guid Id { get; private set; }
    public TriageDecision? Decision { get; private set; }
    public DateTimeOffset RecordedAt { get; private set; }
    public string? ModelVersion { get; private set; }
    public int Sequence { get; private set; }
    public TriageAttempt? Attempt { get; private set; }

    private TriageDecisionHistory()
    {
    }

    internal TriageDecisionHistory(int sequence, TriageDecision? decision, string? modelVersion, TriageAttempt? attempt = null)
    {
        if (decision is { } value && !Enum.IsDefined(value))
        {
            throw new TriageDomainException("Triage decision is not valid.");
        }

        Id = Guid.NewGuid();
        Decision = decision;
        RecordedAt = DateTimeOffset.UtcNow;
        ModelVersion = NormalizeModelVersion(modelVersion);
        Sequence = sequence;
        Attempt = attempt;
    }

    private static string? NormalizeModelVersion(string? modelVersion) =>
        string.IsNullOrWhiteSpace(modelVersion) ? null : modelVersion.Trim();
}
