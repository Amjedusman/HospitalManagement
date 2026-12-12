using HospitalManagement.Domain.Notifications.Enums;
using HospitalManagement.Domain.Notifications.Exceptions;

namespace HospitalManagement.Domain.Notifications.Aggregates;

public sealed class Notification
{
    public Guid Id { get; private set; }
    public Guid RecipientUserAccountId { get; private set; }
    public NotificationChannel Channel { get; private set; }
    public string Subject { get; private set; } = null!;
    public string Body { get; private set; } = null!;
    public NotificationStatus Status { get; private set; }
    public string? FailureReason { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? SentAt { get; private set; }
    public DateTimeOffset? ReadAt { get; private set; }

    private Notification()
    {
    }

    public Notification(Guid recipientUserAccountId, NotificationChannel channel, string subject, string body)
    {
        if (recipientUserAccountId == Guid.Empty)
        {
            throw new NotificationDomainException("Recipient user account id is required.");
        }

        if (!Enum.IsDefined(channel))
        {
            throw new NotificationDomainException("Notification channel is not valid.");
        }

        if (string.IsNullOrWhiteSpace(subject))
        {
            throw new NotificationDomainException("Notification subject is required.");
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            throw new NotificationDomainException("Notification body is required.");
        }

        var trimmedSubject = subject.Trim();
        var trimmedBody = body.Trim();
        if (trimmedSubject.Length > 200)
        {
            throw new NotificationDomainException("Notification subject cannot exceed 200 characters.");
        }

        if (trimmedBody.Length > 5000)
        {
            throw new NotificationDomainException("Notification body cannot exceed 5000 characters.");
        }

        Id = Guid.NewGuid();
        RecipientUserAccountId = recipientUserAccountId;
        Channel = channel;
        Subject = trimmedSubject;
        Body = trimmedBody;
        Status = NotificationStatus.Pending;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void MarkSent()
    {
        if (Status != NotificationStatus.Pending)
        {
            throw new NotificationDomainException("Only a pending notification can be sent.");
        }

        Status = NotificationStatus.Sent;
        SentAt = DateTimeOffset.UtcNow;
        FailureReason = null;
        Touch();
    }

    public void MarkFailed(string reason)
    {
        if (Status != NotificationStatus.Pending)
        {
            throw new NotificationDomainException("Only a pending notification can fail.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new NotificationDomainException("A failure reason is required.");
        }

        var trimmedReason = reason.Trim();
        if (trimmedReason.Length > 1000)
        {
            throw new NotificationDomainException("Failure reason cannot exceed 1000 characters.");
        }

        Status = NotificationStatus.Failed;
        FailureReason = trimmedReason;
        Touch();
    }

    public void MarkRead()
    {
        if (Status != NotificationStatus.Sent)
        {
            throw new NotificationDomainException("Only a sent notification can be marked as read.");
        }

        Status = NotificationStatus.Read;
        ReadAt = DateTimeOffset.UtcNow;
        Touch();
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
