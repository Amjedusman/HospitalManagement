using HospitalManagement.Domain.Triage.Enums;

namespace HospitalManagement.Domain.Triage.Rules;

public static class TriageDecisionPolicy
{
    public const string Id = "appointment-triage";
    public const string Version = "2.0";

    public static (UrgencyBand Band, TriageDecision Decision) Classify(double score)
    {
        if (!double.IsFinite(score) || score is < 0 or > 100)
            throw new ArgumentOutOfRangeException(nameof(score));

        var band = score switch
        {
            < 30 => UrgencyBand.Routine,
            < 61 => UrgencyBand.Soon,
            < 80 => UrgencyBand.Urgent,
            _ => UrgencyBand.Emergency
        };
        return (band, DecisionForBand(band));
    }

    public static TriageDecision DecisionForBand(UrgencyBand band) => band switch
    {
        UrgencyBand.Routine => TriageDecision.Routine,
        UrgencyBand.Soon => TriageDecision.Soon,
        UrgencyBand.Urgent or UrgencyBand.Emergency => TriageDecision.ReferToClinicalStaff,
        _ => throw new ArgumentOutOfRangeException(nameof(band))
    };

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
