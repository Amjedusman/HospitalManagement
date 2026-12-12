namespace HospitalManagement.Application.Features.Scheduling.DTO.Responses;

public enum SchedulingFailure
{
    InvalidCandidate,
    PatientNotFound,
    TimeOutsideBookingWindow,
    ConfigurationUnavailable,
    FacilityClosed,
    UnsuitableResource,
    RequiredResourceMissing,
    UnsupportedRequiredResource,
    ClinicianNotAssigned,
    IncompleteAvailability,
    ReservationConflict
}

public sealed record SchedulingValidationResult(
    SchedulingFailure? Failure = null, string? Resource = null, int? RequiredQuantity = null)
{
    public bool IsSchedulable => Failure is null;
}
