using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Scheduling.Facilities.Exceptions;

public sealed class FacilityDomainException : DomainException
{
    public FacilityDomainException(string message) : base(message)
    {
    }
}
