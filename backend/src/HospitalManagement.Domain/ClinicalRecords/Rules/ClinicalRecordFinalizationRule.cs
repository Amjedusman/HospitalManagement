using HospitalManagement.Domain.ClinicalRecords.Aggregates;
using HospitalManagement.Domain.ClinicalRecords.Enums;
using HospitalManagement.Domain.ClinicalRecords.Exceptions;

namespace HospitalManagement.Domain.ClinicalRecords.Rules;

public static class ClinicalRecordFinalizationRule
{
    public static void EnsureCanFinalize(ClinicalRecord record)
    {
        if (record is null)
        {
            throw new ArgumentNullException(nameof(record));
        }

        if (record.Status != ClinicalRecordStatus.Draft)
        {
            throw new ClinicalRecordDomainException("Only a draft clinical record can be finalized.");
        }

        if (record.Notes.Count == 0)
        {
            throw new ClinicalRecordDomainException("A clinical record must contain at least one note before it can be finalized.");
        }
    }
}
