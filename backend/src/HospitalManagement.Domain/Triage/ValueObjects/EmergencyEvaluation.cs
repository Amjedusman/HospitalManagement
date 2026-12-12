namespace HospitalManagement.Domain.Triage.ValueObjects;

/// <summary>
/// Result of evaluating the separate emergency safety policy. The matched
/// symptom list and guidance wording are supplied by clinically approved policy
/// data; the domain does not hard-code clinical advice.
/// </summary>
public sealed record EmergencyEvaluation
{
    public bool RequiresEmergencyHandling { get; }
    public IReadOnlyCollection<string> MatchedSymptoms { get; }
    public string Guidance { get; }

    public EmergencyEvaluation(
        bool requiresEmergencyHandling,
        IEnumerable<string> matchedSymptoms,
        string guidance)
    {
        if (matchedSymptoms is null)
        {
            throw new ArgumentNullException(nameof(matchedSymptoms));
        }

        if (string.IsNullOrWhiteSpace(guidance))
        {
            throw new ArgumentException("Guidance message is required.", nameof(guidance));
        }

        var matches = matchedSymptoms
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (requiresEmergencyHandling && matches.Length == 0)
        {
            throw new ArgumentException(
                "Matched symptoms are required when emergency handling is indicated.",
                nameof(matchedSymptoms));
        }

        RequiresEmergencyHandling = requiresEmergencyHandling;
        MatchedSymptoms = Array.AsReadOnly(matches);
        Guidance = guidance.Trim();
    }
}
