namespace HospitalManagement.Domain.HealthcareProfessionals.StaffMembers.Enums;

/// <summary>Administrative operations that are explicitly restricted by staff role.</summary>
public enum StaffAction
{
    ManageAppointments,
    ManagePatientCheckIn,
    VerifyInsurance,
    ManageMedicalRecords,
    ManageBilling
}
