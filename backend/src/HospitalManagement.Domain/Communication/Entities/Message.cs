using HospitalManagement.Domain.Communication.Enums;
using HospitalManagement.Domain.Communication.Exceptions;

namespace HospitalManagement.Domain.Communication.Entities;

public sealed class Message
{
    public Guid Id { get; private set; }
    public Guid SenderId { get; private set; }
    public MessageSenderRole SenderRole { get; private set; }
    public string Content { get; private set; } = null!;
    public DateTimeOffset SentAt { get; private set; }
    public MessageStatus Status { get; private set; }

    private Message()
    {
    }

    internal Message(Guid senderId, MessageSenderRole senderRole, string content)
    {
        if (senderId == Guid.Empty)
        {
            throw new CommunicationDomainException("Message sender id is required.");
        }

        if (!Enum.IsDefined(senderRole))
        {
            throw new CommunicationDomainException("Message sender role is not valid.");
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            throw new CommunicationDomainException("Message content is required.");
        }

        var trimmed = content.Trim();
        if (trimmed.Length > 5000)
        {
            throw new CommunicationDomainException("Message content cannot exceed 5000 characters.");
        }

        Id = Guid.NewGuid();
        SenderId = senderId;
        SenderRole = senderRole;
        Content = trimmed;
        SentAt = DateTimeOffset.UtcNow;
        Status = MessageStatus.Sent;
    }

    public void MarkRead()
    {
        if (Status == MessageStatus.Read)
        {
            throw new CommunicationDomainException("Message is already marked as read.");
        }

        Status = MessageStatus.Read;
    }
}
