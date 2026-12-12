using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Administrators.Exceptions;

public sealed class AdministratorDomainException : DomainException
{
    public AdministratorDomainException(string message) : base(message)
    {
    }
}
