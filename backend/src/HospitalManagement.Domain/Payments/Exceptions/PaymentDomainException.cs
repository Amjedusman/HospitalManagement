using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Payments.Exceptions;

public sealed class PaymentDomainException : DomainException
{
    public PaymentDomainException(string message) : base(message)
    {
    }
}
