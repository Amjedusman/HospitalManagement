using HospitalManagement.Application.Abstractions.Persistence.Repositories;
using HospitalManagement.Application.Features.AppointmentRequests;
using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Application.Features.Scheduling.DTO.Responses;
using HospitalManagement.Application.Features.Scheduling.Interfaces;
using HospitalManagement.Domain.Appointments.Aggregates;
using HospitalManagement.Domain.Appointments.Enums;
using HospitalManagement.Domain.Appointments.ValueObjects;
using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Rules;
using HospitalManagement.Domain.HealthcareProfessionals.Nurses.Rules;
using HospitalManagement.Domain.PortalConfiguration.Rules;
using HospitalManagement.Domain.Scheduling.Availability.Aggregates;
using HospitalManagement.Domain.Scheduling.Availability.Enums;
using HospitalManagement.Domain.Scheduling.Services;

namespace HospitalManagement.Application.Features.Scheduling.Services;

internal sealed class SchedulingService(
    ISchedulingRepository repository,
    IPortalSettingsRepository portalSettings,
    AppointmentRequestOptions options,
    TimeProvider clock) : ISchedulingService
{
    public async Task<IReadOnlyList<Availability>> LookupAsync(
        Guid facilityId, AvailabilityResourceType resourceType, Guid resourceId,
        AppointmentSchedule interval, CancellationToken cancellationToken)
    {
        var matchesFacility = resourceType switch
        {
            AvailabilityResourceType.Doctor => await repository.HasDoctorAssignmentAsync(facilityId, resourceId, cancellationToken),
            AvailabilityResourceType.Nurse => await repository.HasNurseAssignmentAsync(facilityId, resourceId, cancellationToken),
            AvailabilityResourceType.Room => (await repository.FindRoomAsync(resourceId, cancellationToken)) is
                { IsActive: true } room && room.FacilityId == facilityId,
            _ => false
        };

        return matchesFacility
            ? await repository.ReadAvailabilityAsync(facilityId, resourceType, resourceId, interval, cancellationToken)
            : [];
    }

    public async Task<SchedulingValidationResult> ValidateAndStageAsync(
        Appointment appointment, VisitSchedulingRequirements requirements, CancellationToken cancellationToken)
    {
        if (appointment.VisitType != requirements.VisitType || appointment.Status is not (AppointmentStatus.Scheduled or AppointmentStatus.Confirmed) ||
            appointment.Schedule.Start.Offset != TimeSpan.Zero || appointment.Schedule.End.Offset != TimeSpan.Zero)
        {
            return new(SchedulingFailure.InvalidCandidate);
        }

        var candidate = new SchedulingCandidate(SchedulingResources.From(appointment), appointment.Schedule, requirements);
        await repository.AcquireReservationLocksAsync(candidate.Resources, candidate.Schedule, cancellationToken);
        var booked = new List<Guid>();
        var validation = await ValidateCoreAsync(candidate, clock.GetUtcNow(), booked, cancellationToken);
        if (validation.IsSchedulable)
        {
            repository.StageAppointment(appointment);
            if (booked.Count != 0)
                await repository.BookAvailabilityAsync(booked, appointment.Id, cancellationToken);
        }

        return validation;
    }

    public Task<SchedulingValidationResult> ValidateAsync(
        SchedulingCandidate candidate, CancellationToken cancellationToken) =>
        ValidateAsync(candidate, clock.GetUtcNow(), cancellationToken);

    public Task<SchedulingValidationResult> ValidateAsync(
        SchedulingCandidate candidate, DateTimeOffset evaluatedAt, CancellationToken cancellationToken) =>
        ValidateCoreAsync(candidate, evaluatedAt, null, cancellationToken);

    private async Task<SchedulingValidationResult> ValidateCoreAsync(
        SchedulingCandidate candidate, DateTimeOffset evaluatedAt, List<Guid>? booked, CancellationToken cancellationToken)
    {
        var (resources, interval, requirements) = candidate;
        if (resources.PatientId == Guid.Empty || resources.FacilityId == Guid.Empty || resources.DoctorId == Guid.Empty ||
            resources.RoomId == Guid.Empty || resources.NurseId == Guid.Empty ||
            interval.Start.UtcDateTime.Ticks % 10 != 0 || interval.End.UtcDateTime.Ticks % 10 != 0 ||
            !Enum.IsDefined(requirements.VisitType))
        {
            return new(SchedulingFailure.InvalidCandidate);
        }

        if (requirements.AdditionalResources?.FirstOrDefault(resource => resource.IsMandatory) is { } unsupported)
        {
            return new(SchedulingFailure.UnsupportedRequiredResource, unsupported.Name, unsupported.Quantity);
        }

        var settings = options.PortalSettingsId is { } settingsId
            ? await portalSettings.FindByIdAsync(settingsId, cancellationToken)
            : null;
        if (settings is null)
        {
            return new(SchedulingFailure.ConfigurationUnavailable);
        }

        if (interval.Start <= evaluatedAt ||
            !PortalSchedulingRule.IsWithinBookingWindow(settings.SchedulingRules, evaluatedAt, interval.Start))
        {
            return new(SchedulingFailure.TimeOutsideBookingWindow);
        }

        if (!await repository.PatientExistsAsync(resources.PatientId, cancellationToken))
        {
            return new(SchedulingFailure.PatientNotFound, "Patient");
        }

        if (!await repository.FacilityExistsAsync(resources.FacilityId, cancellationToken))
            return new(SchedulingFailure.UnsuitableResource, "Facility");

        if (requirements.RequiredFacilityId is { } requiredFacilityId && resources.FacilityId != requiredFacilityId)
        {
            return new(SchedulingFailure.UnsuitableResource, "Facility");
        }

        if (requirements.RequiresDoctor)
        {
            if (resources.DoctorId is not { } doctorId)
                return new(SchedulingFailure.RequiredResourceMissing, "Doctor");

            var doctor = await repository.FindDoctorAsync(doctorId, cancellationToken, activeOnly: true);
            if (doctor is null || (requirements.DoctorDepartment is { } department &&
                !string.Equals(doctor.Department.Trim(), department, StringComparison.OrdinalIgnoreCase)) ||
                (requirements.DoctorSpecialty is { } doctorSpecialty &&
                !DoctorSuitabilityRule.IsSuitableFor(doctor, doctorSpecialty)))
            {
                return new(SchedulingFailure.UnsuitableResource, "Doctor");
            }

            if (!await repository.HasDoctorAssignmentAsync(resources.FacilityId, doctorId, cancellationToken))
            {
                return new(SchedulingFailure.ClinicianNotAssigned, "Doctor");
            }
        }
        else if (resources.DoctorId.HasValue)
        {
            return new(SchedulingFailure.InvalidCandidate, "Doctor");
        }

        if (resources.NurseId is { } nurseId)
        {
            var nurse = await repository.FindNurseAsync(nurseId, cancellationToken, activeOnly: true);
            if (nurse is null || (requirements.NurseSpecialty is { } nurseSpecialty &&
                !NurseSuitabilityRule.IsSuitableFor(nurse, nurseSpecialty)))
            {
                return new(SchedulingFailure.UnsuitableResource, "Nurse");
            }

            if (!await repository.HasNurseAssignmentAsync(resources.FacilityId, nurseId, cancellationToken))
            {
                return new(SchedulingFailure.ClinicianNotAssigned, "Nurse");
            }
        }
        else if (requirements.RequiresNurse || requirements.NurseSpecialty is not null)
        {
            return new(SchedulingFailure.RequiredResourceMissing, "Nurse");
        }

        if (resources.RoomId is { } roomId)
        {
            var room = await repository.FindRoomAsync(roomId, cancellationToken);
            if (room is null || !room.IsActive || room.FacilityId != resources.FacilityId ||
                (requirements.RoomType is { } roomType && room.RoomType != roomType))
            {
                return new(SchedulingFailure.UnsuitableResource, "Room");
            }

            if (room.ResourceRequirements.FirstOrDefault(resource => resource.IsMandatory) is { } mandatory)
            {
                return new(SchedulingFailure.UnsupportedRequiredResource, mandatory.Name, mandatory.Quantity);
            }
        }
        else if (requirements.RequiresRoom || requirements.RoomType is not null)
        {
            return new(SchedulingFailure.RequiredResourceMissing, "Room");
        }

        var selected = new (AvailabilityResourceType Type, Guid? Id)[]
        {
            (AvailabilityResourceType.Doctor, resources.DoctorId),
            (AvailabilityResourceType.Nurse, resources.NurseId),
            (AvailabilityResourceType.Room, resources.RoomId)
        };

        var protectedInterval = candidate.ProtectedSchedule;
        foreach (var (type, id) in selected)
        {
            if (id is not { } resourceId)
            {
                continue;
            }

            var periods = await repository.ReadAvailabilityAsync(
                resources.FacilityId, type, resourceId, protectedInterval, cancellationToken);
            if (periods.Any(period => period.Status != AvailabilityStatus.Available))
            {
                return new(SchedulingFailure.ReservationConflict, type.ToString());
            }

            if (requirements.RequiresExactSlots)
            {
                for (var start = protectedInterval.Start; start < protectedInterval.End; start = start.AddMinutes(30))
                {
                    var end = start.AddMinutes(30);
                    var match = periods.FirstOrDefault(period => period.Start == start && period.End == end);
                    if (match is null) return new(SchedulingFailure.IncompleteAvailability, type.ToString());
                    booked?.Add(match.Id);
                }
                continue;
            }

            if (!SchedulingConflictPolicy.Covers(periods.Select(period => (period.Start, period.End)),
                interval.Start, interval.End))
            {
                return new(SchedulingFailure.IncompleteAvailability, type.ToString());
            }
        }

        return await repository.HasAppointmentConflictAsync(resources, protectedInterval, cancellationToken)
            ? new(SchedulingFailure.ReservationConflict)
            : new();
    }

}
