using HospitalManagement.Domain.Communication.Entities;
using HospitalManagement.Domain.Communication.Enums;
using HospitalManagement.Domain.Communication.Exceptions;
using HospitalManagement.Domain.Communication.Rules;

namespace HospitalManagement.Domain.Communication.Aggregates;

public sealed class MessageThread
{
    public Guid Id { get; private set; }
    public Guid PatientId { get; private set; }
    public string Subject { get; private set; } = null!;
    public bool IsClosed { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private readonly List<Message> _messages = new();

    public IReadOnlyCollection<Message> Messages => _messages.AsReadOnly();

    private MessageThread()
    {
    }

    public MessageThread(Guid patientId, string subject)
    {
        if (patientId == Guid.Empty)
        {
            throw new CommunicationDomainException("Patient id is required.");
        }

        if (string.IsNullOrWhiteSpace(subject))
        {
            throw new CommunicationDomainException("Thread subject is required.");
        }

        var trimmedSubject = subject.Trim();
        if (trimmedSubject.Length > 200)
        {
            throw new CommunicationDomainException("Thread subject cannot exceed 200 characters.");
        }

        Id = Guid.NewGuid();
        PatientId = patientId;
        Subject = trimmedSubject;
        IsClosed = false;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void PostMessage(Guid senderId, MessageSenderRole senderRole, string content)
    {
        MessageThreadRule.EnsureCanPostMessage(IsClosed);
        _messages.Add(new Message(senderId, senderRole, content));
        Touch();
    }

    public void MarkMessageRead(Guid messageId)
    {
        var message = _messages.FirstOrDefault(m => m.Id == messageId);
        if (message is null)
        {
            throw new CommunicationDomainException("Message is not part of this thread.");
        }

        message.MarkRead();
        Touch();
    }

    public void Close()
    {
        if (IsClosed)
        {
            throw new CommunicationDomainException("Thread is already closed.");
        }

        IsClosed = true;
        Touch();
    }

    public void Reopen()
    {
        if (!IsClosed)
        {
            throw new CommunicationDomainException("Thread is already open.");
        }

        IsClosed = false;
        Touch();
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
