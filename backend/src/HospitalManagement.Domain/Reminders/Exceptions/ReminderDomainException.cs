using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Reminders.Exceptions;

public sealed class ReminderDomainException : DomainException
{
    public ReminderDomainException(string message) : base(message)
    {
    }
}
