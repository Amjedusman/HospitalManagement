using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Scheduling.Availability.Exceptions;

public sealed class AvailabilityDomainException : DomainException
{
    public AvailabilityDomainException(string message) : base(message)
    {
    }
}
