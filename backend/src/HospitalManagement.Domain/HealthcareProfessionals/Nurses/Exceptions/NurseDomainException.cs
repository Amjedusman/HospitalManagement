using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.HealthcareProfessionals.Nurses.Exceptions;

public sealed class NurseDomainException : DomainException
{
    public NurseDomainException(string message) : base(message)
    {
    }
}
