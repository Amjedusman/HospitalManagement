using HospitalManagement.Domain.Notifications.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.Notifications;

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<Notification>
{
    public void Configure(EntityTypeBuilder<Notification> builder)
    {
        builder.ToTable("Notifications");

        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).ValueGeneratedNever();

        builder.Property(n => n.RecipientUserAccountId).IsRequired().HasColumnName("RecipientUserAccountId");
        builder.Property(n => n.Channel).IsRequired().HasStringEnumConversion();
        builder.Property(n => n.Subject).IsRequired().HasMaxLength(200);
        builder.Property(n => n.Body).IsRequired().HasMaxLength(5000);
        builder.Property(n => n.Status).IsRequired().HasStringEnumConversion();
        builder.Property(n => n.FailureReason).HasMaxLength(1000);
        builder.Property(n => n.CreatedAt).IsRequired();
        builder.Property(n => n.UpdatedAt).IsRequired();
        builder.Property(n => n.SentAt);
        builder.Property(n => n.ReadAt);

        builder.HasIndex(n => new { n.RecipientUserAccountId, n.Status, n.CreatedAt })
            .HasDatabaseName("IX_Notifications_Recipient_Status_CreatedAt");
    }
}
