using HospitalManagement.Domain.Medications.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.Medications;

internal sealed class MedicationConfiguration : IEntityTypeConfiguration<Medication>
{
    public void Configure(EntityTypeBuilder<Medication> builder)
    {
        builder.ToTable("Medications");

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();

        builder.Property(m => m.PatientId).IsRequired().HasColumnName("PatientId");
        builder.Property(m => m.PrescriberId).IsRequired().HasColumnName("PrescriberId");
        builder.Property(m => m.Name).IsRequired().HasMaxLength(200);
        builder.Property(m => m.Route).IsRequired().HasStringEnumConversion();
        builder.Property(m => m.StartDate).IsRequired().HasColumnType("date");
        builder.Property(m => m.EndDate).HasColumnType("date");
        builder.Property(m => m.Instructions).IsRequired().HasMaxLength(2000);
        builder.Property(m => m.Status).IsRequired().HasStringEnumConversion();
        builder.Property(m => m.RefillsRemaining).IsRequired();
        builder.Property(m => m.CreatedAt).IsRequired();
        builder.Property(m => m.UpdatedAt).IsRequired();

        builder.OwnsOne(m => m.Dosage, dosage =>
        {
            // Domain does not round dosage amounts; unconstrained numeric preserves them.
            dosage.Property(d => d.Amount).HasColumnName("Dosage_Amount").HasColumnType("numeric").IsRequired();
            dosage.Property(d => d.Unit).HasColumnName("Dosage_Unit").HasMaxLength(50).IsRequired();
            dosage.Property(d => d.Frequency).HasColumnName("Dosage_Frequency").HasMaxLength(100).IsRequired();
        });

        builder.HasIndex(m => m.PatientId).HasDatabaseName("IX_Medications_PatientId");
        builder.HasIndex(m => new { m.Status, m.StartDate })
            .HasDatabaseName("IX_Medications_Status_StartDate");
    }
}
