using HospitalManagement.Domain.Medications.Aggregates;
using HospitalManagement.Domain.Medications.Enums;
using HospitalManagement.Domain.Medications.Exceptions;

namespace HospitalManagement.Domain.Medications.Rules;

public static class MedicationRefillEligibilityRule
{
    public static void EnsureCanRequestRefill(Medication medication, DateOnly today)
    {
        if (medication is null)
        {
            throw new ArgumentNullException(nameof(medication));
        }

        if (medication.Status != MedicationStatus.Active)
        {
            throw new MedicationDomainException("Only an active medication can be refilled.");
        }

        if (medication.StartDate > today)
        {
            throw new MedicationDomainException("The medication course has not started yet.");
        }

        if (medication.EndDate.HasValue && medication.EndDate.Value < today)
        {
            throw new MedicationDomainException("The medication course has ended.");
        }

        if (medication.RefillsRemaining <= 0)
        {
            throw new MedicationDomainException("No refills remain for this medication.");
        }
    }
}
