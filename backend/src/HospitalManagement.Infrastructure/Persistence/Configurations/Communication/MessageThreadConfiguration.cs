using HospitalManagement.Domain.Communication.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.Communication;

internal sealed class MessageThreadConfiguration : IEntityTypeConfiguration<MessageThread>
{
    public void Configure(EntityTypeBuilder<MessageThread> builder)
    {
        builder.ToTable("MessageThreads");

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).ValueGeneratedNever();

        builder.Property(t => t.PatientId).IsRequired().HasColumnName("PatientId");
        builder.Property(t => t.Subject).IsRequired().HasMaxLength(200);
        builder.Property(t => t.IsClosed).IsRequired();
        builder.Property(t => t.CreatedAt).IsRequired();
        builder.Property(t => t.UpdatedAt).IsRequired();

        builder.OwnsMany(t => t.Messages, message =>
        {
            message.ToTable("Messages");
            message.HasKey(m => m.Id);
            message.Property(m => m.Id).ValueGeneratedNever();
            message.WithOwner().HasForeignKey("MessageThreadId");

            // Sender identity/role are scalar data; no polymorphic navigation is modeled.
            message.Property(m => m.SenderId).IsRequired().HasColumnName("SenderId");
            message.Property(m => m.SenderRole).IsRequired().HasStringEnumConversion();
            message.Property(m => m.Content).IsRequired().HasMaxLength(5000);
            message.Property(m => m.SentAt).IsRequired();
            message.Property(m => m.Status).IsRequired().HasStringEnumConversion();
        });

        builder.Navigation(t => t.Messages).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(t => t.PatientId).HasDatabaseName("IX_MessageThreads_PatientId");
    }
}
