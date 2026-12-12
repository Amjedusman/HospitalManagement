using HospitalManagement.Application.Features.Scheduling.DTO.Requests;
using HospitalManagement.Application.Features.Scheduling.DTO.Responses;
using HospitalManagement.Domain.Appointments.Aggregates;
using HospitalManagement.Domain.Appointments.ValueObjects;
using HospitalManagement.Domain.Scheduling.Availability.Aggregates;
using HospitalManagement.Domain.Scheduling.Availability.Enums;

namespace HospitalManagement.Application.Features.Scheduling.Interfaces;

public interface ISchedulingService
{
    Task<IReadOnlyList<Availability>> LookupAsync(
        Guid facilityId, AvailabilityResourceType resourceType, Guid resourceId,
        AppointmentSchedule interval, CancellationToken cancellationToken);

    Task<SchedulingValidationResult> ValidateAsync(SchedulingCandidate candidate, CancellationToken cancellationToken);
    // Read-only proposal validation shares one booking-window snapshot across a bounded search.
    Task<SchedulingValidationResult> ValidateAsync(
        SchedulingCandidate candidate, DateTimeOffset evaluatedAt, CancellationToken cancellationToken);

    // Use a dedicated write scope. The caller must save and commit through its Unit of Work.
    // A successful result stages the appointment only for that transaction.
    Task<SchedulingValidationResult> ValidateAndStageAsync(
        Appointment appointment, VisitSchedulingRequirements requirements, CancellationToken cancellationToken);
}
