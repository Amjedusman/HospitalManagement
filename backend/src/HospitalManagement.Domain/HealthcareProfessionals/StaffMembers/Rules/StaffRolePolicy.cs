using HospitalManagement.Domain.HealthcareProfessionals.StaffMembers.Enums;
using HospitalManagement.Domain.HealthcareProfessionals.StaffMembers.Exceptions;

namespace HospitalManagement.Domain.HealthcareProfessionals.StaffMembers.Rules;

/// <summary>
/// Explicit role policy: a staff member may perform only the administrative
/// operations granted to their role. This is a domain policy, not an
/// authentication/authorization mechanism.
/// </summary>
public static class StaffRolePolicy
{
    public static bool CanPerform(StaffRole role, StaffAction action) =>
        (role, action) switch
        {
            (StaffRole.Receptionist, StaffAction.ManageAppointments) => true,
            (StaffRole.Receptionist, StaffAction.ManagePatientCheckIn) => true,
            (StaffRole.InsuranceVerifier, StaffAction.VerifyInsurance) => true,
            (StaffRole.MedicalRecordsStaff, StaffAction.ManageMedicalRecords) => true,
            (StaffRole.BillingStaff, StaffAction.ManageBilling) => true,
            _ => false
        };

    public static void EnsureCanPerform(StaffRole role, StaffAction action)
    {
        if (!CanPerform(role, action))
        {
            throw new StaffMemberDomainException(
                $"Staff role '{role}' is not authorized to perform '{action}'.");
        }
    }
}
