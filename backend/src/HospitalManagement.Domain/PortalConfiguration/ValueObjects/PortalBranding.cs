using HospitalManagement.Domain.UserAccounts.ValueObjects;

namespace HospitalManagement.Domain.PortalConfiguration.ValueObjects;

public sealed record PortalBranding
{
    public string PortalName { get; }
    public EmailAddress SupportEmail { get; }
    public string SupportPhone { get; }
    public string? LogoUrl { get; }

    public PortalBranding(string portalName, EmailAddress supportEmail, string supportPhone, string? logoUrl = null)
    {
        if (string.IsNullOrWhiteSpace(portalName))
        {
            throw new ArgumentException("Portal name is required.", nameof(portalName));
        }

        if (string.IsNullOrWhiteSpace(supportPhone))
        {
            throw new ArgumentException("Support phone is required.", nameof(supportPhone));
        }

        var trimmedName = portalName.Trim();
        var trimmedPhone = supportPhone.Trim();
        if (trimmedName.Length > 150)
        {
            throw new ArgumentException("Portal name cannot exceed 150 characters.", nameof(portalName));
        }

        if (trimmedPhone.Length > 30)
        {
            throw new ArgumentException("Support phone cannot exceed 30 characters.", nameof(supportPhone));
        }

        string? normalizedLogoUrl = null;
        if (!string.IsNullOrWhiteSpace(logoUrl))
        {
            var trimmedLogo = logoUrl.Trim();
            if (!Uri.TryCreate(trimmedLogo, UriKind.Absolute, out _))
            {
                throw new ArgumentException("Logo URL must be an absolute URL.", nameof(logoUrl));
            }

            normalizedLogoUrl = trimmedLogo;
        }

        PortalName = trimmedName;
        SupportEmail = supportEmail ?? throw new ArgumentNullException(nameof(supportEmail));
        SupportPhone = trimmedPhone;
        LogoUrl = normalizedLogoUrl;
    }
}
