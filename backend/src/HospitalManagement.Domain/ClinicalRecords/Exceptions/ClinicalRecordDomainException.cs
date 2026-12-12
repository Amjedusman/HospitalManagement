using HospitalManagement.Domain.Common;

namespace HospitalManagement.Domain.ClinicalRecords.Exceptions;

public sealed class ClinicalRecordDomainException : DomainException
{
    public ClinicalRecordDomainException(string message) : base(message)
    {
    }
}
