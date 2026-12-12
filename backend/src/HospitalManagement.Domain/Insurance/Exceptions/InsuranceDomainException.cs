using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Insurance.Exceptions;

public sealed class InsuranceDomainException : DomainException
{
    public InsuranceDomainException(string message) : base(message)
    {
    }
}
