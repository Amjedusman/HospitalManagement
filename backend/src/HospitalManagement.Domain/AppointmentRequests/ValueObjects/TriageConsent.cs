namespace HospitalManagement.Domain.AppointmentRequests.ValueObjects;

public sealed record TriageConsent
{
    public bool IsGranted { get; }
    public DateTimeOffset? GrantedAt { get; }
    public string? ConsentVersion { get; }

    public TriageConsent(bool isGranted, DateTimeOffset? grantedAt = null, string? consentVersion = null)
    {
        if (isGranted && grantedAt is null)
        {
            throw new ArgumentException("Granted time is required when consent is granted.", nameof(grantedAt));
        }

        if (!isGranted && grantedAt is not null)
        {
            throw new ArgumentException("Granted time must be empty when consent is not granted.", nameof(grantedAt));
        }

        IsGranted = isGranted;
        GrantedAt = grantedAt;
        ConsentVersion = string.IsNullOrWhiteSpace(consentVersion) ? null : consentVersion.Trim();
    }

    public static TriageConsent NotGranted() => new(false);

    public static TriageConsent Granted(string? consentVersion = null) =>
        new(true, DateTimeOffset.UtcNow, consentVersion);
}
