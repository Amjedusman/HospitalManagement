using HospitalManagement.Domain.Triage.Entities;
using HospitalManagement.Domain.Triage.Enums;
using HospitalManagement.Domain.Triage.Exceptions;
using HospitalManagement.Domain.Triage.Rules;
using HospitalManagement.Domain.Triage.ValueObjects;

namespace HospitalManagement.Domain.Triage.Aggregates;

public sealed class TriageAssessment
{
    public Guid Id { get; private set; }
    public Guid AppointmentRequestId { get; private set; }
    public TriageDecision? PredictedDecision { get; private set; }
    public DateTimeOffset? AssessedAt { get; private set; }
    public string? ModelVersion { get; private set; }

    private readonly List<TriageDecisionHistory> _decisionHistory = new();

    public IReadOnlyCollection<TriageDecisionHistory> DecisionHistory => _decisionHistory.AsReadOnly();
    public int LatestSequence => _decisionHistory.Count == 0 ? 0 : _decisionHistory.Max(entry => entry.Sequence);

    private TriageAssessment()
    {
    }

    public TriageAssessment(Guid appointmentRequestId, TriageDecision predictedDecision, string? modelVersion = null)
        : this(appointmentRequestId)
    {
        RecordDecision(predictedDecision, modelVersion);
    }

    public TriageAssessment(Guid appointmentRequestId)
    {
        if (appointmentRequestId == Guid.Empty)
        {
            throw new TriageDomainException("Appointment request id is required.");
        }

        Id = Guid.NewGuid();
        AppointmentRequestId = appointmentRequestId;
    }

    public void RecordDecision(TriageDecision decision, string? modelVersion = null)
    {
        TriageDecisionPolicy.EnsureValidDecision(decision);

        Append(decision, modelVersion, null);
    }

    public void RecordAttempt(TriageAttempt attempt, TriageDecision? decision)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        if ((attempt.Outcome == TriageAttemptOutcome.Decided) != decision.HasValue)
            throw new TriageDomainException("Only a decided attempt can carry a decision.");

        Append(decision, attempt.ModelVersion, attempt);
    }

    private void Append(TriageDecision? decision, string? modelVersion, TriageAttempt? attempt)
    {
        var entry = new TriageDecisionHistory(LatestSequence + 1, decision, modelVersion, attempt);
        _decisionHistory.Add(entry);
        if (decision is { } value)
        {
            PredictedDecision = value;
            AssessedAt = entry.RecordedAt;
            ModelVersion = entry.ModelVersion;
        }
    }
}
