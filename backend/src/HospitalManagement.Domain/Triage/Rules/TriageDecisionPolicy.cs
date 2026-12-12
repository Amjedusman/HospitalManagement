using HospitalManagement.Domain.Triage.Enums;

namespace HospitalManagement.Domain.Triage.Rules;

public static class TriageDecisionPolicy
{
    public const string Id = "appointment-triage";
    public const string Version = "1.0";

    public static TriageDecision Classify(double score)
    {
        if (!double.IsFinite(score) || score is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(score));

        if (score < 30) return TriageDecision.Routine;
        if (score < 61) return TriageDecision.Soon;
        return TriageDecision.ReferToClinicalStaff;
    }

    public static bool RequiresClinicalReferral(TriageDecision decision) =>
        decision == TriageDecision.ReferToClinicalStaff;

    public static bool CanProceedToProposal(TriageDecision decision) =>
        decision is TriageDecision.Routine or TriageDecision.Soon;

    public static void EnsureValidDecision(TriageDecision decision)
    {
        if (!Enum.IsDefined(decision))
        {
            throw new ArgumentOutOfRangeException(nameof(decision), decision, "Triage decision is not valid.");
        }
    }
}
