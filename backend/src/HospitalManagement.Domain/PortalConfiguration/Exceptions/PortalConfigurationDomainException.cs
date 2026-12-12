using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.PortalConfiguration.Exceptions;

public sealed class PortalConfigurationDomainException : DomainException
{
    public PortalConfigurationDomainException(string message) : base(message)
    {
    }
}
