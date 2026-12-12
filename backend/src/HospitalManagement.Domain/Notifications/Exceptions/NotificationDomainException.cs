using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Notifications.Exceptions;

public sealed class NotificationDomainException : DomainException
{
    public NotificationDomainException(string message) : base(message)
    {
    }
}
