using HospitalManagement.Domain.UserAccounts.ValueObjects;

namespace HospitalManagement.Domain.Patients.ValueObjects;

/// <summary>
/// Preferred healthcare communication details. The email here is distinct from
/// the login/account email held by <see cref="EmailAddress"/> on UserAccount.
/// </summary>
public sealed record ContactInformation
{
    public EmailAddress Email { get; }
    public PhoneNumber PhoneNumber { get; }
    public Address? Address { get; }

    public ContactInformation(EmailAddress email, PhoneNumber phoneNumber, Address? address)
    {
        Email = email ?? throw new ArgumentNullException(nameof(email));
        PhoneNumber = phoneNumber ?? throw new ArgumentNullException(nameof(phoneNumber));
        Address = address;
    }
}
