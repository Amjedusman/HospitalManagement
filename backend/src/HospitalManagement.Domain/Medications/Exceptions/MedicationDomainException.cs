using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.Medications.Exceptions;

public sealed class MedicationDomainException : DomainException
{
    public MedicationDomainException(string message) : base(message)
    {
    }
}
