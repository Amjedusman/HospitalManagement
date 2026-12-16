using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Application.Features.Scheduling.DTO.Responses;
using HospitalManagement.Application.Features.Scheduling.Interfaces;
using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Domain.Appointments.ValueObjects;
using HospitalManagement.Domain.PortalConfiguration.Rules;
using HospitalManagement.Domain.Scheduling.Availability.Aggregates;
using HospitalManagement.Domain.Scheduling.Availability.Enums;
using HospitalManagement.Domain.Triage.Enums;

namespace HospitalManagement.Application.Features.AppointmentRequests.Services;

internal sealed class ProposalCandidateSearch(
    ISchedulingRepository repository,
    ISchedulingService scheduling,
    ProposalArbitration arbitration,
    IPortalSettingsRepository portalSettings,
    AppointmentRequestOptions options,
    TimeProvider clock)
{
    private const int TicksPerMicrosecond = 10;

    public async Task<ProposalSearchResult> FindAsync(Guid patientId, AppointmentPreferences preferences,
        UrgencyBand band, VisitSchedulingRequirements requirements, TimeSpan duration, CancellationToken cancellationToken)
    {
        var settings = options.PortalSettingsId is { } id ? await portalSettings.FindByIdAsync(id, cancellationToken) : null;
        if (settings is null)
        {
            return new(null, ProposalGenerationOutcome.ConfigurationInvalid, "portal_booking_policy_unavailable");
        }

        var now = clock.GetUtcNow();
        var (first, last) = PortalSchedulingRule.GetBookingWindow(settings.SchedulingRules, now);
        first = CeilingToMicrosecond(first > now ? first : now.AddTicks(1));
        last = FloorToMicrosecond(last);
        if (band is UrgencyBand.Routine or UrgencyBand.Soon)
        {
            if (preferences.EarliestDate is not { } earliest)
            {
                return new(null, ProposalGenerationOutcome.ValidationFailed, "preferred_date_missing");
            }

            var preferredStart = UtcMidnight(earliest);
            if (preferredStart > first)
            {
                first = preferredStart;
            }

            if (band == UrgencyBand.Routine && preferences.LatestDate is { } latest && latest != DateOnly.MaxValue)
            {
                var preferredEnd = UtcMidnight(latest.AddDays(1)).AddTicks(-TicksPerMicrosecond);
                if (preferredEnd < last)
                {
                    last = preferredEnd;
                }
            }
        }

        if (first > last)
        {
            return NoCandidate();
        }

        var coverageWindow = new AppointmentSchedule(first, last.Add(duration).AddMinutes(30));
        requirements = AppointmentProposalPolicy.ApplyPreferences(requirements, preferences);
        if (requirements.RequiredFacilityId is not { } selectedFacilityId)
            return new(null, ProposalGenerationOutcome.ValidationFailed, "preferred_facility_missing");

        var facilities = await repository.ListFacilitiesAsync(cancellationToken);
        SchedulingCandidate? best = null;
        ProposalSearchResult? undiscovered = null;
        foreach (var facility in facilities)
        {
            var facilityId = facility.Id;
            if (facilityId != selectedFacilityId)
                continue;

            var assigned = await repository.FindFacilityResourcesAsync(
                facilityId, requirements.RequiresNurse, requirements.RequiresRoom, cancellationToken,
                requirements.DoctorDepartment, requirements.RequiresDoctor, requirements.RoomType);
            if ((requirements.RequiresDoctor && assigned.DoctorIds.Count == 0) || (requirements.RequiresNurse && assigned.NurseIds.Count == 0) ||
                (requirements.RequiresRoom && assigned.RoomIds.Count == 0))
            {
                continue;
            }

            IReadOnlyList<ResourceWindows> doctors = requirements.RequiresDoctor
                ? await ReadResourceWindowsAsync(facilityId, AvailabilityResourceType.Doctor, assigned.DoctorIds, coverageWindow, cancellationToken)
                : [ResourceWindows.Unneeded];
            IReadOnlyList<ResourceWindows> nurses = requirements.RequiresNurse
                ? await ReadResourceWindowsAsync(facilityId, AvailabilityResourceType.Nurse, assigned.NurseIds, coverageWindow, cancellationToken)
                : [ResourceWindows.Unneeded];
            IReadOnlyList<ResourceWindows> rooms = requirements.RequiresRoom
                ? await ReadResourceWindowsAsync(facilityId, AvailabilityResourceType.Room, assigned.RoomIds, coverageWindow, cancellationToken)
                : [ResourceWindows.Unneeded];
            if (doctors.Count == 0 || nurses.Count == 0 || rooms.Count == 0)
            {
                continue;
            }

            foreach (var doctor in doctors)
            foreach (var nurse in nurses)
            foreach (var room in rooms)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var resources = new SchedulingResources(patientId, facilityId, doctor.Id, nurse.Id, room.Id);
                var startingResource = requirements.RequiresDoctor ? doctor : room;
                foreach (var start in startingResource.Starts)
                {
                    if (start < first || start > last)
                    {
                        continue;
                    }

                    var end = start.Add(duration);
                    var candidate = new SchedulingCandidate(resources, new AppointmentSchedule(start, end), requirements);
                    if (best is not null && Compare(candidate, best, preferences, band) >= 0)
                    {
                        continue;
                    }

                    if (!doctor.Covers(start, end) || !nurse.Covers(start, end) || !room.Covers(start, end))
                    {
                        continue;
                    }

                    var validation = await scheduling.ValidateAsync(candidate, now, cancellationToken);
                    if (validation.IsSchedulable && !await arbitration.IsOutrankedAsync(candidate, band, now, cancellationToken))
                    {
                        best = candidate;
                    }

                    if (validation.Failure == SchedulingFailure.ConfigurationUnavailable)
                    {
                        undiscovered = new(null, ProposalGenerationOutcome.ConfigurationInvalid, "candidate_configuration_unavailable");
                    }
                    else if (validation.Failure is SchedulingFailure.InvalidCandidate or SchedulingFailure.PatientNotFound or
                        SchedulingFailure.RequiredResourceMissing)
                    {
                        return new(null, ProposalGenerationOutcome.ValidationFailed, "candidate_validation_failed");
                    }
                }
            }
        }

        return best is not null ? new(best, ProposalGenerationOutcome.Created, "candidate_selected")
            : undiscovered ?? NoCandidate();
    }

    private async Task<IReadOnlyList<ResourceWindows>> ReadResourceWindowsAsync(Guid facilityId,
        AvailabilityResourceType type, IReadOnlyList<Guid> ids, AppointmentSchedule interval, CancellationToken cancellationToken)
    {
        var available = new List<ResourceWindows>();
        foreach (var id in ids)
        {
            var periods = await repository.ReadAvailabilityAsync(facilityId, type, id, interval, cancellationToken);
            if (periods.Any(period => period.Status == AvailabilityStatus.Available))
            {
                available.Add(new(id, periods));
            }
        }

        return available;
    }

    internal static int Compare(SchedulingCandidate left, SchedulingCandidate right,
        AppointmentPreferences preferences, UrgencyBand band)
    {
        var byTime = left.Schedule.Start.CompareTo(right.Schedule.Start);
        if (band != UrgencyBand.Urgent)
        {
            var day = left.Schedule.Start.UtcDateTime.Date.CompareTo(right.Schedule.Start.UtcDateTime.Date);
            if (day != 0) return day;
            var period = PeriodRank(left.Schedule.Start, preferences.PreferredTimeOfDay)
                .CompareTo(PeriodRank(right.Schedule.Start, preferences.PreferredTimeOfDay));
            if (period != 0) return period;
        }
        var byPreferences = CountMatches(right.Resources, preferences).CompareTo(CountMatches(left.Resources, preferences));
        var rank = band switch
        {
            UrgencyBand.Routine => byPreferences != 0 ? byPreferences : byTime,
            UrgencyBand.Soon => byTime != 0 ? byTime : byPreferences,
            _ => byTime
        };
        if (rank != 0)
        {
            return rank;
        }

        return (left.Resources.FacilityId, left.Resources.DoctorId, left.Resources.NurseId, left.Resources.RoomId)
            .CompareTo((right.Resources.FacilityId, right.Resources.DoctorId, right.Resources.NurseId, right.Resources.RoomId));
    }

    private static int PeriodRank(DateTimeOffset start, PreferredTimeOfDay preferred)
    {
        var time = start.UtcDateTime.TimeOfDay;
        var period = time < TimeSpan.FromHours(12) ? PreferredTimeOfDay.Morning :
            time < TimeSpan.FromMinutes(1050) ? PreferredTimeOfDay.Afternoon : PreferredTimeOfDay.Evening;
        return preferred == PreferredTimeOfDay.Any || preferred == period ? 0 : 1;
    }

    private static int CountMatches(SchedulingResources resources, AppointmentPreferences preferences) =>
        (resources.DoctorId.HasValue && resources.DoctorId == preferences.PreferredDoctorId ? 1 : 0) +
        (resources.FacilityId == preferences.PreferredFacilityId ? 1 : 0);

    private static DateTimeOffset UtcMidnight(DateOnly date) => new(date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
    internal static DateTimeOffset FloorToMicrosecond(DateTimeOffset instant) =>
        new(instant.UtcTicks - instant.UtcTicks % TicksPerMicrosecond, TimeSpan.Zero);

    private static DateTimeOffset CeilingToMicrosecond(DateTimeOffset instant)
    {
        var floor = FloorToMicrosecond(instant);
        return floor == instant ? floor : floor.AddTicks(TicksPerMicrosecond);
    }

    private static ProposalSearchResult NoCandidate() =>
        new(null, ProposalGenerationOutcome.NoSuitableCandidate, "no_suitable_candidate");

    private sealed class ResourceWindows(Guid? id, IReadOnlyList<Availability> periods)
    {
        public static ResourceWindows Unneeded { get; } = new(null, []);
        public Guid? Id { get; } = id;

        public IEnumerable<DateTimeOffset> Starts => periods.Where(period =>
            period.Status == AvailabilityStatus.Available && period.End - period.Start == TimeSpan.FromMinutes(30))
            .Select(period => period.Start).Distinct();

        public bool Covers(DateTimeOffset start, DateTimeOffset end)
        {
            if (Id is null) return true;
            for (var cursor = start; cursor < end; cursor = cursor.AddMinutes(30))
            {
                var next = cursor.AddMinutes(30);
                if (!periods.Any(period => period.Status == AvailabilityStatus.Available &&
                    period.Start == cursor && period.End == next)) return false;
            }
            return true;
        }
    }
}

internal sealed record ProposalSearchResult(
    SchedulingCandidate? Candidate, ProposalGenerationOutcome Outcome, string ReasonCode);
