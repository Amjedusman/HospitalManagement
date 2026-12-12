using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Billing.Exceptions;

public sealed class BillingDomainException : DomainException
{
    public BillingDomainException(string message) : base(message)
    {
    }
}
