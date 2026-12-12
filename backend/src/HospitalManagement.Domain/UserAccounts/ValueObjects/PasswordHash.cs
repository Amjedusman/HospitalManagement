namespace HospitalManagement.Domain.UserAccounts.ValueObjects;

/// <summary>
/// A password hash supplied by the application/security layer. The domain never
/// receives or stores a raw password.
/// </summary>
public sealed record PasswordHash
{
    public string Value { get; }

    public PasswordHash(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException("Password hash is required.", nameof(value));
        }

        var trimmed = value.Trim();
        if (trimmed.Length > 512)
        {
            throw new ArgumentException("Password hash is too long.", nameof(value));
        }

        Value = trimmed;
    }

    public override string ToString() => "[REDACTED]";
}
