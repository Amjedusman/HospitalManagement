using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Aggregates;
using HospitalManagement.Domain.HealthcareProfessionals.Doctors.Exceptions;

namespace HospitalManagement.Domain.HealthcareProfessionals.Doctors.Rules;

public static class DoctorSuitabilityRule
{
    public static bool IsSuitableFor(Doctor doctor, string requiredSpecialty)
    {
        if (doctor is null)
        {
            throw new ArgumentNullException(nameof(doctor));
        }

        if (string.IsNullOrWhiteSpace(requiredSpecialty))
        {
            return false;
        }

        var specialty = requiredSpecialty.Trim();
        return doctor.Specialties.Any(
            s => string.Equals(s.Name, specialty, StringComparison.OrdinalIgnoreCase));
    }

    public static void EnsureSuitableFor(Doctor doctor, string requiredSpecialty)
    {
        if (!IsSuitableFor(doctor, requiredSpecialty))
        {
            throw new DoctorDomainException(
                $"Doctor is not qualified for the required specialty '{requiredSpecialty}'.");
        }
    }
}
