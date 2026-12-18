using HospitalManagement.Domain.AppointmentRequests.Enums;
using HospitalManagement.Domain.AppointmentRequests.Rules;
using HospitalManagement.Domain.Appointments.Enums;
using HospitalManagement.Domain.Appointments.Exceptions;
using HospitalManagement.Domain.Appointments.Rules;
using HospitalManagement.Domain.Appointments.ValueObjects;

namespace HospitalManagement.Domain.Appointments.Aggregates;

public sealed class Appointment
{
    public Guid Id { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid? DoctorId { get; private set; }
    public VisitType? VisitType { get; private set; }
    public Guid FacilityId { get; private set; }
    public Guid? RoomId { get; private set; }
    public Guid? NurseId { get; private set; }
    public Guid? AppointmentRequestId { get; private set; }
    public AppointmentSchedule Schedule { get; private set; } = null!;
    public AppointmentStatus Status { get; private set; }
    public string ReasonForVisit { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? ConfirmedAt { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public string? CancellationReason { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public DateTimeOffset? NoShowAt { get; private set; }

    private Appointment()
    {
    }

    public Appointment(
        Guid patientId,
        Guid? doctorId,
        Guid facilityId,
        Guid? roomId,
        AppointmentSchedule schedule,
        string reasonForVisit,
        VisitType visitType,
        Guid? appointmentRequestId = null,
        Guid? nurseId = null)
    {
        if (patientId == Guid.Empty)
        {
            throw new AppointmentDomainException("Patient id is required.");
        }

        if (!Enum.IsDefined(visitType))
        {
            throw new AppointmentDomainException("A valid visit type is required.");
        }

        if (doctorId == Guid.Empty || doctorId.HasValue != VisitTypeResourceRule.RequiresDoctor(visitType))
        {
            throw new AppointmentDomainException("The doctor assignment must match the visit type.");
        }

        if (facilityId == Guid.Empty)
        {
            throw new AppointmentDomainException("Facility id is required.");
        }

        if (roomId == Guid.Empty)
        {
            throw new AppointmentDomainException("Room id cannot be empty.");
        }

        if (nurseId == Guid.Empty)
        {
            throw new AppointmentDomainException("Nurse id cannot be empty.");
        }

        if (appointmentRequestId == Guid.Empty)
        {
            throw new AppointmentDomainException("Appointment request id cannot be empty.");
        }

        if (string.IsNullOrWhiteSpace(reasonForVisit))
        {
            throw new AppointmentDomainException("Reason for visit is required.");
        }

        PatientId = patientId;
        DoctorId = doctorId;
        VisitType = visitType;
        FacilityId = facilityId;
        RoomId = roomId;
        NurseId = nurseId;
        AppointmentRequestId = appointmentRequestId;
        Schedule = schedule ?? throw new ArgumentNullException(nameof(schedule));

        var trimmedReason = reasonForVisit.Trim();
        if (trimmedReason.Length > 500)
        {
            throw new AppointmentDomainException("Reason for visit cannot exceed 500 characters.");
        }

        ReasonForVisit = trimmedReason;
        Status = AppointmentStatus.Scheduled;

        Id = Guid.NewGuid();
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void Confirm()
    {
        if (!AppointmentStatusTransitionRule.CanConfirm(Status))
        {
            throw new AppointmentDomainException("Only a scheduled appointment can be confirmed.");
        }

        Status = AppointmentStatus.Confirmed;
        ConfirmedAt = DateTimeOffset.UtcNow;
        Touch();
    }

    public void Reschedule(AppointmentSchedule newSchedule)
    {
        if (!AppointmentStatusTransitionRule.CanReschedule(Status))
        {
            throw new AppointmentDomainException("The appointment cannot be rescheduled in its current state.");
        }

        Schedule = newSchedule ?? throw new ArgumentNullException(nameof(newSchedule));
        Status = AppointmentStatus.Scheduled;
        ConfirmedAt = null;
        Touch();
    }

    public void Cancel(string reason) => Cancel(reason, DateTimeOffset.UtcNow);

    public void Cancel(string reason, DateTimeOffset cancelledAt)
    {
        if (!AppointmentStatusTransitionRule.CanCancel(Status))
        {
            throw new AppointmentDomainException("The appointment cannot be cancelled in its current state.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new AppointmentDomainException("A cancellation reason is required.");
        }

        var trimmedReason = reason.Trim();
        if (trimmedReason.Length > 500)
        {
            throw new AppointmentDomainException("Cancellation reason cannot exceed 500 characters.");
        }

        Status = AppointmentStatus.Cancelled;
        CancelledAt = cancelledAt.ToUniversalTime();
        CancellationReason = trimmedReason;
        UpdatedAt = CancelledAt.Value;
    }

    public void MarkCompleted()
    {
        if (!AppointmentStatusTransitionRule.CanComplete(Status))
        {
            throw new AppointmentDomainException("Only a confirmed appointment can be marked completed.");
        }

        Status = AppointmentStatus.Completed;
        CompletedAt = DateTimeOffset.UtcNow;
        Touch();
    }

    public void MarkNoShow()
    {
        if (!AppointmentStatusTransitionRule.CanMarkNoShow(Status))
        {
            throw new AppointmentDomainException("Only a confirmed appointment can be marked as a no-show.");
        }

        Status = AppointmentStatus.NoShow;
        NoShowAt = DateTimeOffset.UtcNow;
        Touch();
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
