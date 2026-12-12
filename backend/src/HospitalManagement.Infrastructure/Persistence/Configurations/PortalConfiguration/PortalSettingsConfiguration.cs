using HospitalManagement.Domain.PortalConfiguration.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.PortalConfiguration;

internal sealed class PortalSettingsConfiguration : IEntityTypeConfiguration<PortalSettings>
{
    public void Configure(EntityTypeBuilder<PortalSettings> builder)
    {
        builder.ToTable("PortalSettings");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.CreatedAt).IsRequired();
        builder.Property(s => s.UpdatedAt).IsRequired();

        // SupportEmail is converted to a scalar so EF can bind the Branding constructor.
        builder.OwnsOne(s => s.Branding, branding =>
        {
            branding.Property(b => b.PortalName).HasColumnName("Branding_PortalName").HasMaxLength(150).IsRequired();
            branding.Property(b => b.SupportEmail).HasConversion(ValueObjectConverters.EmailAddress)
                .HasColumnName("Branding_SupportEmail").HasMaxLength(254).IsRequired();
            branding.Property(b => b.SupportPhone).HasColumnName("Branding_SupportPhone").HasMaxLength(30).IsRequired();
            branding.Property(b => b.LogoUrl).HasColumnName("Branding_LogoUrl");
        });

        builder.OwnsOne(s => s.SchedulingRules, rules =>
        {
            rules.Property(r => r.MinLeadTimeHours).HasColumnName("SchedulingRules_MinLeadTimeHours").IsRequired();
            rules.Property(r => r.MaxAdvanceBookingDays).HasColumnName("SchedulingRules_MaxAdvanceBookingDays").IsRequired();
            rules.Property(r => r.CancellationWindowHours).HasColumnName("SchedulingRules_CancellationWindowHours").IsRequired();
        });

        builder.OwnsOne(s => s.FeatureFlags, flags =>
        {
            flags.Property(f => f.SelfRegistrationEnabled).HasColumnName("Flags_SelfRegistrationEnabled").IsRequired();
            flags.Property(f => f.OnlineAppointmentRequestsEnabled).HasColumnName("Flags_OnlineAppointmentRequestsEnabled").IsRequired();
            flags.Property(f => f.RefillRequestsEnabled).HasColumnName("Flags_RefillRequestsEnabled").IsRequired();
            flags.Property(f => f.SecureMessagingEnabled).HasColumnName("Flags_SecureMessagingEnabled").IsRequired();
            flags.Property(f => f.DocumentUploadEnabled).HasColumnName("Flags_DocumentUploadEnabled").IsRequired();
        });

        // No singleton/constant-key constraint: the domain does not define PortalSettings as a singleton.
    }
}
