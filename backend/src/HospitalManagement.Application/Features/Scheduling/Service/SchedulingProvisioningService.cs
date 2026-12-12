using System.Globalization;
using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Application.Features.Scheduling.Interfaces;
using HospitalManagement.Domain.Appointments.ValueObjects;
using HospitalManagement.Domain.Scheduling.Availability.Aggregates;
using HospitalManagement.Domain.Scheduling.Availability.Enums;
using HospitalManagement.Domain.Scheduling.Facilities.Aggregates;
using HospitalManagement.Domain.Scheduling.Facilities.Entities;
using HospitalManagement.Domain.Scheduling.Facilities.ValueObjects;
using HospitalManagement.Domain.Scheduling.Services;

namespace HospitalManagement.Application.Features.Scheduling.Services;

internal sealed class SchedulingProvisioningService(
    ISchedulingRepository repository,
    IUnitOfWork unitOfWork,
    IFacilityTimeZone timeZone,
    TimeProvider clock) : ISchedulingProvisioningService
{
    public async Task ImportAsync(SchedulingProvisioningInput input, CancellationToken cancellationToken)
    {
        RejectIf(input.Facilities.Count == 0 ||
                 input.Facilities.Any(facility => facility.FacilityId == Guid.Empty) ||
                 input.Facilities.Select(facility => facility.FacilityId).Distinct().Count() != input.Facilities.Count,
            "The import requires unique, nonempty facility identifiers.");

        var facilities = input.Facilities.Select(Prepare).ToArray();
        var resourceKeys = facilities.SelectMany(facility =>
            facility.Periods.Select(period => (period.ResourceType, period.ResourceId))
                .Concat(facility.DoctorIds.Select(id => (AvailabilityResourceType.Doctor, id)))
                .Concat(facility.NurseIds.Select(id => (AvailabilityResourceType.Nurse, id))))
            .Distinct().ToArray();

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        var committed = false;
        try
        {
            await repository.AcquireProvisioningLocksAsync(
                facilities.Select(facility => facility.Id).ToArray(), resourceKeys, cancellationToken);
            var additions = new List<FacilityAdditions>();
            foreach (var facility in facilities)
            {
                additions.Add(await ValidateFacilityAsync(facility, cancellationToken));
            }

            foreach (var changes in additions)
            {
                if (changes.NewPolicy is { } policy)
                {
                    repository.AddWeeklyPolicy(changes.Facility, policy);
                }

                foreach (var dateOverride in changes.Overrides)
                {
                    repository.AddOverride(changes.Facility.Id, dateOverride);
                }

                foreach (var assignment in changes.Doctors)
                {
                    repository.AddDoctorAssignment(assignment);
                }

                foreach (var assignment in changes.Nurses)
                {
                    repository.AddNurseAssignment(assignment);
                }

                foreach (var period in changes.Periods)
                {
                    repository.AddAvailability(period);
                }
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitTransactionAsync(cancellationToken);
            committed = true;
        }
        finally
        {
            if (!committed)
            {
                await unitOfWork.RollbackTransactionAsync(CancellationToken.None);
            }
        }
    }

    private FacilityBatch Prepare(FacilityProvisioningInput input)
    {
        var overrides = (input.Overrides ?? []).Select(item => new FacilityOperatingHoursOverride(item.Date,
            item.Intervals.Select(interval => new LocalOperatingInterval(interval.StartMinute, interval.EndMinute)))).ToArray();
        RejectIf(overrides.Select(item => item.Date).Distinct().Count() != overrides.Length,
            "Only one override is allowed for each facility date.");

        FacilityOperatingSchedule? policy = null;
        if (input.TimeZoneId is not null || input.WeeklyHours is not null || input.SupportedVisitTypes is not null)
        {
            var zone = timeZone.FindCanonicalId(input.TimeZoneId);
            if (zone is null || input.WeeklyHours is null || input.SupportedVisitTypes is null)
            {
                throw new SchedulingProvisioningException("Supply a recognized IANA zone, weekly hours, and supported visit types together.");
            }

            policy = new FacilityOperatingSchedule(zone,
                input.WeeklyHours.Select(item => (item.Day, new LocalOperatingInterval(item.StartMinute, item.EndMinute))),
                input.SupportedVisitTypes, overrides);
        }

        var doctors = (input.DoctorIds ?? []).Distinct().ToArray();
        var nurses = (input.NurseIds ?? []).Distinct().ToArray();
        RejectIf(doctors.Contains(Guid.Empty) || nurses.Contains(Guid.Empty), "Clinician identifiers cannot be empty.");

        var periods = (input.Availability ?? []).Select(item => PreparePeriod(input.FacilityId, item)).ToArray();
        foreach (var group in periods.GroupBy(period => (period.ResourceType, period.ResourceId)))
        {
            var validated = new List<Availability>();
            foreach (var period in group.OrderBy(period => period.Start))
            {
                if (validated.Any(existing => SamePeriod(existing, period)))
                {
                    continue;
                }

                RejectIf(SchedulingConflictPolicy.HasConflict(validated, period.Start, period.End),
                    "The batch contains conflicting availability periods for a resource.");
                validated.Add(period);
            }
        }

        return new(input.FacilityId, policy, overrides, doctors, nurses, periods);
    }

    private static Availability PreparePeriod(Guid facilityId, AvailabilityInput input)
    {
        var period = new Availability(input.ResourceType, input.ResourceId, ParseInstant(input.Start), ParseInstant(input.End),
            input.ResourceType == AvailabilityResourceType.Room ? null : facilityId);
        if (input.Blocked)
        {
            period.Block();
        }

        return period;
    }

    private static DateTimeOffset ParseInstant(string value)
    {
        // Require the offset in the original string before parsing with any framework defaults.
        var timestamp = value.EndsWith('Z') ? value[..^1] + "+00:00" : value;
        if (!DateTimeOffset.TryParseExact(timestamp,
            ["yyyy-MM-dd'T'HH:mm:sszzz", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFzzz"],
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var instant))
        {
            throw new SchedulingProvisioningException("Availability timestamps require ISO 8601 seconds and an explicit offset or Z. Use at most six fractional digits.");
        }

        return instant.ToUniversalTime();
    }

    private async Task<FacilityAdditions> ValidateFacilityAsync(FacilityBatch batch, CancellationToken cancellationToken)
    {
        var facility = await repository.FindFacilityForProvisioningAsync(batch.Id, cancellationToken)
            ?? throw new SchedulingProvisioningException($"Facility {batch.Id} does not exist.");
        var existingPolicy = await repository.ReadFacilityScheduleAsync(
            batch.Id, DateOnly.MinValue, DateOnly.MinValue, cancellationToken);
        if (existingPolicy is not null && batch.Policy is not null)
        {
            RejectIf(!existingPolicy.HasSameWeeklyPolicy(batch.Policy),
                $"The import cannot replace the operating policy for facility {batch.Id}.");
        }

        var newPolicy = existingPolicy is null ? batch.Policy : null;
        var effectivePolicy = existingPolicy ?? batch.Policy
            ?? throw new SchedulingProvisioningException($"Facility {batch.Id} requires an operating policy.");
        var additions = new FacilityAdditions(facility, newPolicy, [], [], [], []);
        var overridesByDate = batch.Overrides.ToDictionary(item => item.Date);
        foreach (var dateOverride in batch.Overrides)
        {
            var previous = await repository.ReadOverrideAsync(batch.Id, dateOverride.Date, cancellationToken);
            if (previous is null)
            {
                additions.Overrides.Add(dateOverride);
            }
            else
            {
                RejectIf(!previous.Intervals.SequenceEqual(dateOverride.Intervals),
                    $"The import cannot replace the override on {dateOverride.Date:yyyy-MM-dd} for facility {batch.Id}.");
            }
        }

        if (newPolicy is not null || additions.Overrides.Count != 0)
        {
            foreach (var appointment in await repository.ReadActiveFacilityAppointmentsAsync(
                batch.Id, clock.GetUtcNow(), cancellationToken))
            {
                var (first, last) = SchedulingService.FacilityDates(appointment);
                var relevantOverrides = new List<FacilityOperatingHoursOverride>();
                for (var day = first.DayNumber; day <= last.DayNumber; day++)
                {
                    var date = DateOnly.FromDayNumber(day);
                    var dateOverride = overridesByDate.GetValueOrDefault(date) ??
                        await repository.ReadOverrideAsync(batch.Id, date, cancellationToken);
                    if (dateOverride is not null)
                    {
                        relevantOverrides.Add(dateOverride);
                    }
                }

                var proposedPolicy = new FacilityOperatingSchedule(effectivePolicy.TimeZoneId, effectivePolicy.WeeklyHours,
                    effectivePolicy.SupportedVisitTypes, relevantOverrides);
                if (newPolicy is not null || additions.Overrides.Any(item => item.Date >= first && item.Date <= last))
                {
                    RejectIf(!timeZone.IsOpen(proposedPolicy, appointment),
                        $"Operating hours would leave an active appointment outside opening hours at facility {batch.Id}.");
                }
            }
        }

        foreach (var id in batch.DoctorIds)
        {
            RejectIf(await repository.FindDoctorAsync(id, cancellationToken) is null, $"Doctor {id} does not exist.");
            if (!await repository.HasDoctorAssignmentAsync(batch.Id, id, cancellationToken))
            {
                additions.Doctors.Add(new(batch.Id, id));
            }
        }

        foreach (var id in batch.NurseIds)
        {
            RejectIf(await repository.FindNurseAsync(id, cancellationToken) is null, $"Nurse {id} does not exist.");
            if (!await repository.HasNurseAssignmentAsync(batch.Id, id, cancellationToken))
            {
                additions.Nurses.Add(new(batch.Id, id));
            }
        }

        foreach (var period in batch.Periods)
        {
            await ValidatePeriodAsync(batch, additions, period, cancellationToken);
        }

        return additions;
    }

    private async Task ValidatePeriodAsync(
        FacilityBatch batch, FacilityAdditions additions, Availability period, CancellationToken cancellationToken)
    {
        var resourceId = period.ResourceId;
        var valid = period.ResourceType switch
        {
            AvailabilityResourceType.Doctor => batch.DoctorIds.Contains(resourceId) ||
                await repository.HasDoctorAssignmentAsync(batch.Id, resourceId, cancellationToken),
            AvailabilityResourceType.Nurse => batch.NurseIds.Contains(resourceId) ||
                await repository.HasNurseAssignmentAsync(batch.Id, resourceId, cancellationToken),
            AvailabilityResourceType.Room => (await repository.FindRoomAsync(resourceId, cancellationToken)) is
                { IsActive: true } room && room.FacilityId == batch.Id,
            _ => false
        };

        RejectIf(!valid, $"Resource {period.ResourceType} {resourceId} is unavailable for provisioning at facility {batch.Id}.");
        var interval = new AppointmentSchedule(period.Start, period.End);
        var existing = await repository.ReadAvailabilityAsync(
            batch.Id, period.ResourceType, resourceId, interval, cancellationToken);

        var conflicts = existing.Where(other => !SamePeriod(other, period)).ToArray();
        RejectIf(conflicts.Length != 0, $"Availability conflicts with a persisted period for resource {resourceId}.");
        if (existing.Count != 0 || additions.Periods.Any(other => SamePeriod(other, period)))
        {
            return;
        }

        if (period.Status == AvailabilityStatus.Blocked)
        {
            var resources = new SchedulingResources(Guid.Empty, batch.Id,
                period.ResourceType == AvailabilityResourceType.Doctor ? resourceId : Guid.Empty,
                period.ResourceType == AvailabilityResourceType.Nurse ? resourceId : null,
                period.ResourceType == AvailabilityResourceType.Room ? resourceId : null);
            RejectIf(await repository.HasAppointmentConflictAsync(resources, interval, cancellationToken, atSelectedFacilityOnly: true),
                $"Blocked availability would conflict with an active appointment for resource {resourceId}.");
        }

        additions.Periods.Add(period);
    }

    private static bool SamePeriod(Availability first, Availability second) =>
        first.ResourceType == second.ResourceType && first.ResourceId == second.ResourceId &&
        first.FacilityId == second.FacilityId && first.Start == second.Start && first.End == second.End &&
        first.Status == second.Status;

    private static void RejectIf(bool condition, string message)
    {
        if (condition)
        {
            throw new SchedulingProvisioningException(message);
        }
    }

    private sealed record FacilityBatch(Guid Id, FacilityOperatingSchedule? Policy,
        FacilityOperatingHoursOverride[] Overrides, Guid[] DoctorIds, Guid[] NurseIds, Availability[] Periods);

    private sealed record FacilityAdditions(Facility Facility, FacilityOperatingSchedule? NewPolicy,
        List<FacilityOperatingHoursOverride> Overrides, List<DoctorFacilityAssignment> Doctors,
        List<NurseFacilityAssignment> Nurses, List<Availability> Periods);
}
