using HospitalManagement.Domain.Patients.Exceptions;
using HospitalManagement.Domain.Patients.ValueObjects;


namespace HospitalManagement.Domain.Patients.Aggregates;

public sealed class Patient
{
    public Guid Id { get; private set; }
    public Guid UserAccountId { get; private set; }
    public PatientDemographics Demographics { get; private set; } = null!;
    public ContactInformation ContactInformation { get; private set; } = null!;
    public EmergencyContact? EmergencyContact { get; private set; }
    public DateTimeOffset RegisteredAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private Patient()
    {
    }

    public Patient(
        Guid userAccountId,
        PatientDemographics demographics,
        ContactInformation contactInformation,
        EmergencyContact? emergencyContact = null)
    {
        if (userAccountId == Guid.Empty)
        {
            throw new PatientDomainException("User account id is required.");
        }

        Demographics = demographics ?? throw new ArgumentNullException(nameof(demographics));
        ContactInformation = contactInformation ?? throw new ArgumentNullException(nameof(contactInformation));
        EmergencyContact = emergencyContact;

        Id = Guid.NewGuid();
        UserAccountId = userAccountId;
        RegisteredAt = DateTimeOffset.UtcNow;
        UpdatedAt = RegisteredAt;
    }

    public void UpdateDemographics(PatientDemographics demographics)
    {
        Demographics = demographics ?? throw new ArgumentNullException(nameof(demographics));
        Touch();
    }

    public void UpdateContactInformation(ContactInformation contactInformation)
    {
        ContactInformation = contactInformation ?? throw new ArgumentNullException(nameof(contactInformation));
        Touch();
    }

    public void UpdateEmergencyContact(EmergencyContact emergencyContact)
    {
        EmergencyContact = emergencyContact ?? throw new ArgumentNullException(nameof(emergencyContact));
        Touch();
    }

    public void RemoveEmergencyContact()
    {
        if (EmergencyContact is null)
        {
            throw new PatientDomainException("No emergency contact is recorded.");
        }

        EmergencyContact = null;
        Touch();
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
