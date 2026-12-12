using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.RefillRequests.Exceptions;

public sealed class RefillRequestDomainException : DomainException
{
    public RefillRequestDomainException(string message) : base(message)
    {
    }
}
