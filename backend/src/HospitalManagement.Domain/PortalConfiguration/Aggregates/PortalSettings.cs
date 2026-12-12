using HospitalManagement.Domain.PortalConfiguration.ValueObjects;

namespace HospitalManagement.Domain.PortalConfiguration.Aggregates;

public sealed class PortalSettings
{
    public Guid Id { get; private set; }
    public PortalBranding Branding { get; private set; } = null!;
    public PortalSchedulingRules SchedulingRules { get; private set; } = null!;
    public PortalFeatureFlags FeatureFlags { get; private set; } = null!;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private PortalSettings()
    {
    }

    public PortalSettings(
        PortalBranding branding,
        PortalSchedulingRules schedulingRules,
        PortalFeatureFlags featureFlags)
    {
        Branding = branding ?? throw new ArgumentNullException(nameof(branding));
        SchedulingRules = schedulingRules ?? throw new ArgumentNullException(nameof(schedulingRules));
        FeatureFlags = featureFlags ?? throw new ArgumentNullException(nameof(featureFlags));

        Id = Guid.NewGuid();
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void UpdateBranding(PortalBranding branding)
    {
        Branding = branding ?? throw new ArgumentNullException(nameof(branding));
        Touch();
    }

    public void UpdateSchedulingRules(PortalSchedulingRules schedulingRules)
    {
        SchedulingRules = schedulingRules ?? throw new ArgumentNullException(nameof(schedulingRules));
        Touch();
    }

    public void UpdateFeatureFlags(PortalFeatureFlags featureFlags)
    {
        FeatureFlags = featureFlags ?? throw new ArgumentNullException(nameof(featureFlags));
        Touch();
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
