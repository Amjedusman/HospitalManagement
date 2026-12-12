using HospitalManagement.Domain.Triage.ValueObjects;

namespace HospitalManagement.Domain.Triage.Rules;

/// <summary>
/// Emergency handling is deliberately separate from the AI classifier output.
/// The symptom keywords and guidance wording are injected by the application
/// from clinically approved policy data; this class does not invent or approve
/// a symptom list. A classifier result of Routine or Soon must never bypass this
/// safety evaluation.
/// </summary>
public sealed class EmergencySymptomPolicy
{
    private readonly IReadOnlyCollection<string> _emergencyKeywords;
    private readonly string _guidanceMessage;

    public EmergencySymptomPolicy(IEnumerable<string> emergencyKeywords, string guidanceMessage)
    {
        if (emergencyKeywords is null)
        {
            throw new ArgumentNullException(nameof(emergencyKeywords));
        }

        var keywords = emergencyKeywords
            .Where(k => !string.IsNullOrWhiteSpace(k))
            .Select(k => k.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (keywords.Length == 0)
        {
            throw new ArgumentException(
                "At least one clinically approved emergency keyword is required.",
                nameof(emergencyKeywords));
        }

        if (string.IsNullOrWhiteSpace(guidanceMessage))
        {
            throw new ArgumentException("Guidance message is required.", nameof(guidanceMessage));
        }

        _emergencyKeywords = Array.AsReadOnly(keywords);
        _guidanceMessage = guidanceMessage.Trim();
    }

    public EmergencyEvaluation Evaluate(string symptomText)
    {
        if (string.IsNullOrWhiteSpace(symptomText))
        {
            return new EmergencyEvaluation(false, Array.Empty<string>(), _guidanceMessage);
        }

        var matches = _emergencyKeywords
            .Where(k => symptomText.Contains(k, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        return new EmergencyEvaluation(matches.Length > 0, matches, _guidanceMessage);
    }

    public EmergencyEvaluation EvaluateCatalogueRules(IReadOnlyCollection<string> selectedRules)
    {
        var matches = _emergencyKeywords.Where(selectedRules.Contains).ToArray();
        return new EmergencyEvaluation(matches.Length > 0, matches, _guidanceMessage);
    }
}
