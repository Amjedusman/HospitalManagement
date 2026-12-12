using HospitalManagement.Domain.Patients.ValueObjects;
using HospitalManagement.Domain.UserAccounts.ValueObjects;

namespace HospitalManagement.Domain.Scheduling.Facilities.ValueObjects;

public sealed record FacilityContact
{
    public PhoneNumber PhoneNumber { get; }
    public EmailAddress? Email { get; }

    public FacilityContact(PhoneNumber phoneNumber, EmailAddress? email = null)
    {
        PhoneNumber = phoneNumber ?? throw new ArgumentNullException(nameof(phoneNumber));
        Email = email;
    }
}
