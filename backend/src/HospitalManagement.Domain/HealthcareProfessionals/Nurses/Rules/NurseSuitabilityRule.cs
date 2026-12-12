using HospitalManagement.Domain.HealthcareProfessionals.Nurses.Aggregates;
using HospitalManagement.Domain.HealthcareProfessionals.Nurses.Exceptions;

namespace HospitalManagement.Domain.HealthcareProfessionals.Nurses.Rules;

public static class NurseSuitabilityRule
{
    public static bool IsSuitableFor(Nurse nurse, string requiredSpecialty)
    {
        if (nurse is null)
        {
            throw new ArgumentNullException(nameof(nurse));
        }

        if (string.IsNullOrWhiteSpace(requiredSpecialty))
        {
            return false;
        }

        var specialty = requiredSpecialty.Trim();
        return nurse.NursingSpecialties.Any(
            s => string.Equals(s.Name, specialty, StringComparison.OrdinalIgnoreCase));
    }

    public static void EnsureSuitableFor(Nurse nurse, string requiredSpecialty)
    {
        if (!IsSuitableFor(nurse, requiredSpecialty))
        {
            throw new NurseDomainException(
                $"Nurse is not qualified for the required specialty '{requiredSpecialty}'.");
        }
    }
}
