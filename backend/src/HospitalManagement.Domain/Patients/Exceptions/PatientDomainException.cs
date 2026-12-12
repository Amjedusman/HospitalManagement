using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Patients.Exceptions;

public sealed class PatientDomainException : DomainException
{
    public PatientDomainException(string message) : base(message)
    {
    }
}
