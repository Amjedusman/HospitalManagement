using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Triage.Exceptions;

public sealed class TriageDomainException : DomainException
{
    public TriageDomainException(string message) : base(message)
    {
    }
}
