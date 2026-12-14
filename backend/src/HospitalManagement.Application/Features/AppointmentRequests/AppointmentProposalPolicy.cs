using System.Globalization;
using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Domain.Scheduling.Rooms.Enums;

namespace HospitalManagement.Application.Features.AppointmentRequests;

internal static class AppointmentProposalPolicy
{
    internal static VisitSchedulingRequirements ApplyPreferences(
        VisitSchedulingRequirements requirements, AppointmentPreferences preferences) =>
        requirements with
        {
            RequiredFacilityId = preferences.PreferredFacilityId,
            DoctorDepartment = preferences.Department
        };

    internal static bool TryReadLifetime(AppointmentProposalOptions options, out TimeSpan lifetime) =>
        TryReadMinutes(options.LifetimeMinutes, out lifetime);

    internal static bool TryReadRequirements(AppointmentProposalOptions options, VisitType visitType,
        out VisitSchedulingRequirements requirements, out TimeSpan duration)
    {
        requirements = null!;
        duration = default;
        if (!Enum.IsDefined(visitType) || !options.VisitTypes.TryGetValue(visitType.ToString(), out var policy) ||
            policy is null || !TryReadMinutes(policy.DurationMinutes, out duration) ||
            !bool.TryParse(policy.RequiresNurse, out var nurse) || !bool.TryParse(policy.RequiresRoom, out var room) ||
            (policy.DoctorSpecialty is not null && string.IsNullOrWhiteSpace(policy.DoctorSpecialty)) ||
            (policy.NurseSpecialty is not null && (!nurse || string.IsNullOrWhiteSpace(policy.NurseSpecialty))))
            return false;

        RoomType? roomType = null;
        if (policy.RoomType is { } type)
        {
            if (!room || !Enum.GetNames<RoomType>().Contains(type, StringComparer.OrdinalIgnoreCase) ||
                !Enum.TryParse<RoomType>(type, ignoreCase: true, out var parsed))
                return false;

            roomType = parsed;
        }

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
