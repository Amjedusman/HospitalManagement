using System.Globalization;
using HospitalManagement.Application.Abstractions.Persistence;
using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Application.Features.Scheduling.Interfaces;
using HospitalManagement.Domain.Appointments.ValueObjects;
using HospitalManagement.Domain.Scheduling.Availability.Aggregates;
using HospitalManagement.Domain.Scheduling.Availability.Enums;
using HospitalManagement.Domain.Scheduling.Facilities.Entities;
using HospitalManagement.Application.Features.AppointmentRequests;
using HospitalManagement.Application.Features.Scheduling.DTO.Responses;
using HospitalManagement.Domain.Scheduling.Services;

namespace HospitalManagement.Application.Features.Scheduling.Services;

internal sealed class SchedulingProvisioningService(
    ISchedulingRepository repository,
    IUnitOfWork unitOfWork,
    IPortalSettingsRepository portalSettings,
    AppointmentRequestOptions options,
    TimeProvider clock) : ISchedulingProvisioningService
{
    public async Task<FacilityDetails?> FindFacilityAsync(Guid id, CancellationToken ct)
    {
        var facility = await repository.FindFacilityForProvisioningAsync(id, ct);
        return facility is null ? null : new(facility.Id, facility.Name, facility.Address.City,
            facility.Address.Country, facility.TimeZoneId);
    }

    public async Task<IReadOnlyList<FacilityDoctor>?> ListDoctorsAsync(Guid id, CancellationToken ct) =>
        await repository.FacilityExistsAsync(id, ct) ? await repository.ListFacilityDoctorsAsync(id, ct) : null;

    public async Task<IReadOnlyList<FacilityNurse>?> ListNursesAsync(Guid id, CancellationToken ct) =>
        await repository.FacilityExistsAsync(id, ct) ? await repository.ListFacilityNursesAsync(id, ct) : null;

    public async Task<IReadOnlyList<FacilityRoom>?> ListRoomsAsync(Guid id, CancellationToken ct) =>
        await repository.FacilityExistsAsync(id, ct) ? await repository.ListFacilityRoomsAsync(id, ct) : null;

    public async Task<SeedAvailabilityResult?> SeedAsync(Guid id, CancellationToken ct)
    {
        var first = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var settings = options.PortalSettingsId is { } settingsId ? await portalSettings.FindByIdAsync(settingsId, ct) : null;
        var days = settings?.SchedulingRules.MaxAdvanceBookingDays;
        if (days is not (>= 1 and <= 365))
            throw new SchedulingProvisioningException("The configured booking horizon is unavailable.");

        var last = first.AddDays(days.GetValueOrDefault() - 1);
        var horizon = new AppointmentSchedule(UtcStart(first), UtcStart(last.AddDays(1)));
        await unitOfWork.BeginTransactionAsync(ct);
        var committed = false;
        try
        {
            await repository.AcquireProvisioningLocksAsync([id], [], ct);
            if (!await repository.FacilityExistsAsync(id, ct)) return null;

            var resources = await repository.FindFacilityResourcesAsync(id, true, true, ct);
            var keys = resources.DoctorIds.Select(key => (AvailabilityResourceType.Doctor, key))
                .Concat(resources.NurseIds.Select(key => (AvailabilityResourceType.Nurse, key)))
                .Concat(resources.RoomIds.Select(key => (AvailabilityResourceType.Room, key))).ToArray();
            await repository.AcquireProvisioningLocksAsync([], keys, ct);

            var occupied = await repository.ReadOccupiedIntervalsAsync(Guid.Empty, resources, horizon, ct);
            var created = 0;
            var skipped = 0;
            foreach (var (type, resourceId) in keys)
            {
                var periods = await repository.ReadAvailabilityAsync(id, type, resourceId, horizon, ct);
                var conflicts = occupied.Where(row => type switch
                {
                    AvailabilityResourceType.Doctor => row.DoctorId == resourceId,
                    AvailabilityResourceType.Nurse => row.NurseId == resourceId,
                    _ => row.RoomId == resourceId
                }).ToArray();

                for (var date = first; date <= last; date = date.AddDays(1))
                {
                    if (date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;

                    for (var minute = 510; minute < 1050; minute += 30)
                    {
                        if (minute is >= 720 and < 780) continue;
                        var start = UtcStart(date).AddMinutes(minute);
                        var end = start.AddMinutes(30);
                        if (periods.Any(row => row.Start < end && start < row.End) ||
                            conflicts.Any(row => row.Interval.Start < end && start < row.Interval.End))
                        {
                            skipped++;
                            continue;
                        }

                        repository.AddAvailability(Availability.CreateSeeded(type, resourceId, id, start));
                        created++;
                    }
                }
            }

            await unitOfWork.SaveChangesAsync(ct);
            await unitOfWork.CommitTransactionAsync(ct);
            committed = true;
            return new(id, first, last, resources.DoctorIds.Count, resources.NurseIds.Count, resources.RoomIds.Count, created, skipped);
        }
        finally
        {
            if (!committed) await unitOfWork.RollbackTransactionAsync(CancellationToken.None);
        }
    }

    private static DateTimeOffset UtcStart(DateOnly date) => new(date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));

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

        return new(input.FacilityId, doctors, nurses, periods);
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
        RejectIf(!await repository.FacilityExistsAsync(batch.Id, cancellationToken), $"Facility {batch.Id} does not exist.");
        var additions = new FacilityAdditions([], [], []);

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

    private sealed record FacilityBatch(Guid Id, Guid[] DoctorIds, Guid[] NurseIds, Availability[] Periods);
    private sealed record FacilityAdditions(List<DoctorFacilityAssignment> Doctors,
        List<NurseFacilityAssignment> Nurses, List<Availability> Periods);
}
