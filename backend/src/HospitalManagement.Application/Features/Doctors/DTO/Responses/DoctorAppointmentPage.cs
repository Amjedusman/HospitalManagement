namespace HospitalManagement.Application.Features.Doctors.DTO.Responses;

public sealed record DoctorAppointmentItem(
    Guid AppointmentId, string PatientName, string? VisitType, DateTimeOffset Start, DateTimeOffset End,
    string Facility, string? Room, string? FacilityTimeZone);

public sealed record DoctorAppointmentPage(IReadOnlyList<DoctorAppointmentItem> Items, int Page, bool HasMore);

public enum DoctorAppointmentOutcome { Success, Forbidden, NotFound }

public sealed record DoctorAppointmentResult(
    DoctorAppointmentOutcome Outcome, DoctorAppointmentPage? Value = null);
