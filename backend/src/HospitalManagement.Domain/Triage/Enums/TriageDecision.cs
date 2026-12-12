namespace HospitalManagement.Domain.Triage.Enums;

/// <summary>
/// The classifier contract is intentionally limited to three classes. Emergency
/// handling is a separate safety policy and is not a fourth classifier output.
/// </summary>
public enum TriageDecision
{
    Routine,
    Soon,
    ReferToClinicalStaff
}
