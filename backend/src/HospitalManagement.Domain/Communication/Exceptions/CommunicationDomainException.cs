using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Communication.Exceptions;

public sealed class CommunicationDomainException : DomainException
{
    public CommunicationDomainException(string message) : base(message)
    {
    }
}
