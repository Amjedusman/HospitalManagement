using System.Net.Mail;

namespace HospitalManagement.Domain.UserAccounts.ValueObjects;

/// <summary>
/// Login/account email address. This is deliberately separate from a patient's
/// healthcare contact email, even when both initially hold the same value.
/// </summary>
public sealed record EmailAddress
{
    public string Value { get; }

    public EmailAddress(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Email address is required.", nameof(value));
        }

        var trimmed = value.Trim();
        if (trimmed.Length > 254 || !MailAddress.TryCreate(trimmed, out _))
        {
            throw new ArgumentException("Email address is not valid.", nameof(value));
        }

        Value = trimmed;
    }

    public override string ToString() => Value;
}
