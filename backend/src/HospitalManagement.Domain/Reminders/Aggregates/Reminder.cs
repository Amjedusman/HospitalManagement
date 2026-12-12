using HospitalManagement.Domain.Reminders.Enums;
using HospitalManagement.Domain.Reminders.Exceptions;

namespace HospitalManagement.Domain.Reminders.Aggregates;

public sealed class Reminder
{
    public Guid Id { get; private set; }
    public Guid PatientId { get; private set; }
    public ReminderType Type { get; private set; }
    public string Title { get; private set; } = null!;
    public string Message { get; private set; } = null!;
    public DateTimeOffset DueAt { get; private set; }
    public ReminderStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? SentAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public string? CancellationReason { get; private set; }

    private Reminder()
    {
    }

    public Reminder(
        Guid patientId,
        ReminderType type,
        string title,
        string message,
        DateTimeOffset dueAt)
    {
        if (patientId == Guid.Empty)
        {
            throw new ReminderDomainException("Patient id is required.");
        }

        if (!Enum.IsDefined(type))
        {
            throw new ReminderDomainException("Reminder type is not valid.");
        }

        if (dueAt == default)
        {
            throw new ReminderDomainException("Reminder due date is required.");
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new ReminderDomainException("Reminder title is required.");
        }

        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ReminderDomainException("Reminder message is required.");
        }

        var trimmedTitle = title.Trim();
        var trimmedMessage = message.Trim();
        if (trimmedTitle.Length > 200)
        {
            throw new ReminderDomainException("Reminder title cannot exceed 200 characters.");
        }

        if (trimmedMessage.Length > 2000)
        {
            throw new ReminderDomainException("Reminder message cannot exceed 2000 characters.");
        }

        Id = Guid.NewGuid();
        PatientId = patientId;
        Type = type;
        Title = trimmedTitle;
        Message = trimmedMessage;
        DueAt = dueAt;
        Status = ReminderStatus.Scheduled;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void MarkSent()
    {
        if (Status != ReminderStatus.Scheduled)
        {
            throw new ReminderDomainException("Only a scheduled reminder can be sent.");
        }

        Status = ReminderStatus.Sent;
        SentAt = DateTimeOffset.UtcNow;
        Touch();
    }

    public void Complete()
    {
        if (Status is not (ReminderStatus.Scheduled or ReminderStatus.Sent))
        {
            throw new ReminderDomainException("Only a scheduled or sent reminder can be completed.");
        }

        Status = ReminderStatus.Completed;
        CompletedAt = DateTimeOffset.UtcNow;
        Touch();
    }

    public void Cancel(string reason)
    {
        if (Status is not (ReminderStatus.Scheduled or ReminderStatus.Sent))
        {
            throw new ReminderDomainException("Only a scheduled or sent reminder can be cancelled.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ReminderDomainException("A cancellation reason is required.");
        }

        var trimmedReason = reason.Trim();
        if (trimmedReason.Length > 500)
        {
            throw new ReminderDomainException("Cancellation reason cannot exceed 500 characters.");
        }

        Status = ReminderStatus.Cancelled;
        CancelledAt = DateTimeOffset.UtcNow;
        CancellationReason = trimmedReason;
        Touch();
    }

    public void Reschedule(DateTimeOffset dueAt)
    {
        if (Status != ReminderStatus.Scheduled)
        {
            throw new ReminderDomainException("Only a scheduled reminder can be rescheduled.");
        }

        if (dueAt == default)
        {
            throw new ReminderDomainException("Reminder due date is required.");
        }

        DueAt = dueAt;
        Touch();
    }

    public void MarkMissed()
    {
        if (Status != ReminderStatus.Scheduled)
        {
            throw new ReminderDomainException("Only a scheduled reminder can be marked as missed.");
        }

        if (DueAt >= DateTimeOffset.UtcNow)
        {
            throw new ReminderDomainException("The reminder is not due yet.");
        }

        Status = ReminderStatus.Missed;
        Touch();
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
