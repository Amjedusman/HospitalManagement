using System.Globalization;
using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Domain.AppointmentRequests.Rules;
using HospitalManagement.Domain.Scheduling.Rooms.Enums;
using HospitalManagement.Domain.Triage.Enums;
using HospitalManagement.Domain.Triage.Entities;
using HospitalManagement.Domain.Triage.Rules;
using HospitalManagement.Domain.Triage.ValueObjects;
using HospitalManagement.Application.Features.Triage.Services;

namespace HospitalManagement.Application.Features.AppointmentRequests;

internal static class AppointmentProposalPolicy
{
    internal static VisitSchedulingRequirements ApplyPreferences(
        VisitSchedulingRequirements requirements, AppointmentPreferences preferences) =>
        requirements with
        {
            RequiredFacilityId = preferences.PreferredFacilityId,
            DoctorDepartment = requirements.RequiresDoctor ? preferences.Department : null,
            RequiresExactSlots = true
        };

    internal static UrgencyBand? SavedSchedulingBand(TriageDecisionHistory? latest, TriageDecision? decision)
    {
        if (latest is not { Decision: { } saved, Attempt:
            { Outcome: TriageAttemptOutcome.Decided, InferenceStatus: TriageInferenceStatus.Success,
                EmergencyMatched: false, Band: { } band } attempt } ||
            saved != decision || attempt.PolicyId != TriageDecisionPolicy.Id ||
            string.IsNullOrWhiteSpace(attempt.PolicyVersion) || attempt.Reason != PatientTriageStatus.ScoreDecisionReason ||
            !Enum.IsDefined(band) || saved != TriageDecisionPolicy.DecisionForBand(band))
            return null;

        return band;
    }

    internal static bool TryReadLifetime(AppointmentProposalOptions options, out TimeSpan lifetime) =>
        TryReadMinutes(options.LifetimeMinutes, out lifetime);

    internal static bool TryReadRequirements(AppointmentProposalOptions options, VisitType visitType,
        out VisitSchedulingRequirements requirements, out TimeSpan duration, UrgencyBand band = UrgencyBand.Routine)
    {
        requirements = null!;
        duration = TimeSpan.FromMinutes(30);
        if (!Enum.IsDefined(visitType) || !options.VisitTypes.TryGetValue(visitType.ToString(), out var policy) ||
            policy is null || !TryReadMinutes(policy.DurationMinutes, out var routineDuration) ||
            !bool.TryParse(policy.RequiresDoctor, out var doctor) || doctor != VisitTypeResourceRule.RequiresDoctor(visitType) ||
            !bool.TryParse(policy.RequiresNurse, out var nurse) || !bool.TryParse(policy.RequiresRoom, out var room) || !room ||
            (policy.DoctorSpecialty is not null && (!doctor || string.IsNullOrWhiteSpace(policy.DoctorSpecialty))) ||
            (policy.NurseSpecialty is not null && (!nurse || string.IsNullOrWhiteSpace(policy.NurseSpecialty))))
            return false;

        if (policy.RoomType is not { } type ||
            !Enum.GetNames<RoomType>().Contains(type, StringComparer.OrdinalIgnoreCase) ||
            !Enum.TryParse<RoomType>(type, ignoreCase: true, out var roomType))
            return false;

        if (band == UrgencyBand.Routine) duration = routineDuration;
        requirements = new(visitType, nurse, room, policy.DoctorSpecialty?.Trim(), policy.NurseSpecialty?.Trim(), roomType);
        return true;
    }

    private static bool TryReadMinutes(string? input, out TimeSpan value)
    {
        var valid = int.TryParse(input, NumberStyles.None, CultureInfo.InvariantCulture, out var minutes) && minutes > 0;
        value = valid ? TimeSpan.FromMinutes(minutes) : default;
        return valid;
    }
}
