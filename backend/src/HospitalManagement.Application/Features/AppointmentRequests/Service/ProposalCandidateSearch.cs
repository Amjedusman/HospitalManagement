using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.AppointmentRequests.DTO.Responses;
using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Application.Features.Scheduling.DTO.Responses;
using HospitalManagement.Application.Features.Scheduling.Interfaces;
using HospitalManagement.Application.Features.Scheduling.Services;
using HospitalManagement.Domain.AppointmentRequests.ValueObjects;
using HospitalManagement.Domain.Appointments.ValueObjects;
using HospitalManagement.Domain.PortalConfiguration.Rules;
using HospitalManagement.Domain.Scheduling.Availability.Aggregates;
using HospitalManagement.Domain.Scheduling.Availability.Enums;
using HospitalManagement.Domain.Scheduling.Services;
using HospitalManagement.Domain.Triage.Enums;

namespace HospitalManagement.Application.Features.AppointmentRequests.Services;

internal sealed class ProposalCandidateSearch(
    ISchedulingRepository repository,
    ISchedulingService scheduling,
    IFacilityTimeZone timeZone,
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
        if (band == UrgencyBand.Routine)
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

            if (preferences.LatestDate is { } latest && latest != DateOnly.MaxValue)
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

        var startWindow = new AppointmentSchedule(first, last.AddTicks(TicksPerMicrosecond));
        var coverageWindow = new AppointmentSchedule(first, last.Add(duration));
        var (firstDate, lastDate) = SchedulingService.FacilityDates(coverageWindow);
        requirements = AppointmentProposalPolicy.ApplyPreferences(requirements, preferences);
        var facilities = await repository.ListProvisionedFacilitiesAsync(cancellationToken);
        SchedulingCandidate? best = null;
        ProposalSearchResult? undiscovered = null;
        foreach (var facility in facilities)
        {
            var facilityId = facility.Id;
            if (requirements.DoctorDepartment is not null && facilityId != requirements.RequiredFacilityId)
                continue;

            var policy = await repository.ReadFacilityScheduleAsync(facilityId, firstDate, lastDate, cancellationToken);
            if (policy is null || timeZone.FindCanonicalId(policy.TimeZoneId) is null)
            {
                undiscovered = new(null, ProposalGenerationOutcome.ConfigurationInvalid, "facility_policy_unavailable");
                continue;
            }

            var openings = timeZone.FindOpeningBoundaries(policy, startWindow);
            if (openings.Count == 0)
            {
                continue;
            }

            var assigned = await repository.FindFacilityResourcesAsync(
                facilityId, requirements.RequiresNurse, requirements.RequiresRoom, cancellationToken,
                requirements.DoctorDepartment);
            if (assigned.DoctorIds.Count == 0 || (requirements.RequiresNurse && assigned.NurseIds.Count == 0) ||
                (requirements.RequiresRoom && assigned.RoomIds.Count == 0))
            {
                continue;
            }

            var doctors = await ReadResourceWindowsAsync(
                facilityId, AvailabilityResourceType.Doctor, assigned.DoctorIds, coverageWindow, cancellationToken);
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

            var availableResources = new FacilitySchedulingResources(
                PresentIds(doctors), PresentIds(nurses), PresentIds(rooms));
            var occupancy = await repository.ReadOccupiedIntervalsAsync(patientId, availableResources, coverageWindow, cancellationToken);

            foreach (var doctor in doctors)
            foreach (var nurse in nurses)
            foreach (var room in rooms)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var resources = new SchedulingResources(patientId, facilityId, doctor.Id!.Value, nurse.Id, room.Id);
                var starts = new SortedSet<DateTimeOffset>(openings);
                starts.UnionWith(doctor.Boundaries);
                starts.UnionWith(nurse.Boundaries);
                starts.UnionWith(room.Boundaries);
                starts.UnionWith(occupancy.Where(item => Occupies(item, resources)).Select(item => item.Interval.End));

                foreach (var start in starts)
                {
                    if (start < first || start > last)
                    {
                        continue;
                    }

                    var end = start.Add(duration);
                    var candidate = new SchedulingCandidate(resources, new AppointmentSchedule(start, end), requirements);
                    if (best is not null && Compare(candidate, best, preferences, band) >= 0)
                    {
                        break;
                    }

                    if (!doctor.Covers(start, end) || !nurse.Covers(start, end) || !room.Covers(start, end))
                    {
                        continue;
                    }

                    var validation = await scheduling.ValidateAsync(candidate, now, cancellationToken);
                    if (validation.IsSchedulable)
                    {
                        best = candidate;
                        break;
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

    private static Guid[] PresentIds(IEnumerable<ResourceWindows> windows) =>
        windows.Where(window => window.Id.HasValue).Select(window => window.Id!.Value).ToArray();

    private static bool Occupies(OccupiedSchedulingInterval item, SchedulingResources resources) =>
        item.PatientId == resources.PatientId || item.DoctorId == resources.DoctorId ||
        (resources.NurseId.HasValue && item.NurseId == resources.NurseId) ||
        (resources.RoomId.HasValue && item.RoomId == resources.RoomId);

    internal static int Compare(SchedulingCandidate left, SchedulingCandidate right,
        AppointmentPreferences preferences, UrgencyBand band)
    {
        var byTime = left.Schedule.Start.CompareTo(right.Schedule.Start);
        var byPreferences = CountMatches(right.Resources, preferences).CompareTo(CountMatches(left.Resources, preferences));
        var rank = band == UrgencyBand.Routine
            ? (byPreferences != 0 ? byPreferences : byTime)
            : (byTime != 0 ? byTime : byPreferences);
        if (rank != 0)
        {
            return rank;
        }

        return (left.Resources.FacilityId, left.Resources.DoctorId, left.Resources.NurseId, left.Resources.RoomId)
            .CompareTo((right.Resources.FacilityId, right.Resources.DoctorId, right.Resources.NurseId, right.Resources.RoomId));
    }

    private static int CountMatches(SchedulingResources resources, AppointmentPreferences preferences) =>
        (resources.DoctorId == preferences.PreferredDoctorId ? 1 : 0) +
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

        public IEnumerable<DateTimeOffset> Boundaries => periods.Select(period =>
            period.Status == AvailabilityStatus.Available ? period.Start : period.End);

        public bool Covers(DateTimeOffset start, DateTimeOffset end) => Id is null ||
            SchedulingConflictPolicy.Covers(
                periods.Where(period => period.Status == AvailabilityStatus.Available).Select(period => (period.Start, period.End)),
                start, end);
    }
}

internal sealed record ProposalSearchResult(
    SchedulingCandidate? Candidate, ProposalGenerationOutcome Outcome, string ReasonCode);
