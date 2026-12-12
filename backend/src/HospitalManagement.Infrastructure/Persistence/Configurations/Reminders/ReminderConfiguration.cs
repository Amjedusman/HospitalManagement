using HospitalManagement.Domain.Reminders.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.Reminders;

internal sealed class ReminderConfiguration : IEntityTypeConfiguration<Reminder>
{
    public void Configure(EntityTypeBuilder<Reminder> builder)
    {
        builder.ToTable("Reminders");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.PatientId).IsRequired().HasColumnName("PatientId");
        builder.Property(r => r.Type).IsRequired().HasStringEnumConversion();
        builder.Property(r => r.Title).IsRequired().HasMaxLength(200);
        builder.Property(r => r.Message).IsRequired().HasMaxLength(2000);
        builder.Property(r => r.DueAt).IsRequired();
        builder.Property(r => r.Status).IsRequired().HasStringEnumConversion();
        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.UpdatedAt).IsRequired();
        builder.Property(r => r.SentAt);
        builder.Property(r => r.CompletedAt);
        builder.Property(r => r.CancelledAt);
        builder.Property(r => r.CancellationReason).HasMaxLength(500);

        builder.HasIndex(r => new { r.PatientId, r.Status, r.DueAt })
            .HasDatabaseName("IX_Reminders_Patient_Status_DueAt");
    }
}
