namespace HospitalManagement.Domain.PortalConfiguration.ValueObjects;

public sealed record PortalFeatureFlags
{
    public bool SelfRegistrationEnabled { get; }
    public bool OnlineAppointmentRequestsEnabled { get; }
    public bool RefillRequestsEnabled { get; }
    public bool SecureMessagingEnabled { get; }
    public bool DocumentUploadEnabled { get; }

    public PortalFeatureFlags(
        bool selfRegistrationEnabled,
        bool onlineAppointmentRequestsEnabled,
        bool refillRequestsEnabled,
        bool secureMessagingEnabled,
        bool documentUploadEnabled)
    {
        SelfRegistrationEnabled = selfRegistrationEnabled;
        OnlineAppointmentRequestsEnabled = onlineAppointmentRequestsEnabled;
        RefillRequestsEnabled = refillRequestsEnabled;
        SecureMessagingEnabled = secureMessagingEnabled;
        DocumentUploadEnabled = documentUploadEnabled;
    }
}
