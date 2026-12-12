using HospitalManagement.Domain.ClinicalRecords.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.ClinicalRecords;

internal sealed class ClinicalRecordConfiguration : IEntityTypeConfiguration<ClinicalRecord>
{
    public void Configure(EntityTypeBuilder<ClinicalRecord> builder)
    {
        builder.ToTable("ClinicalRecords");

        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.PatientId).IsRequired().HasColumnName("PatientId");
        builder.Property(c => c.HealthcareProfessionalId).IsRequired().HasColumnName("HealthcareProfessionalId");
        builder.Property(c => c.AppointmentId).HasColumnName("AppointmentId");
        builder.Property(c => c.RecordType).IsRequired().HasStringEnumConversion();
        builder.Property(c => c.Title).IsRequired().HasMaxLength(200);
        builder.Property(c => c.Status).IsRequired().HasStringEnumConversion();
        builder.Property(c => c.Summary);
        builder.Property(c => c.AmendmentReason).HasMaxLength(1000);
        builder.Property(c => c.CreatedAt).IsRequired();
        builder.Property(c => c.UpdatedAt).IsRequired();
        builder.Property(c => c.FinalizedAt);

        builder.OwnsOne(c => c.VitalSigns, vitals =>
        {
            // Domain does not round these measurements; unconstrained numeric preserves them.
            vitals.Property(v => v.TemperatureCelsius).HasColumnName("VitalSigns_TemperatureCelsius").HasColumnType("numeric");
            vitals.Property(v => v.SystolicBloodPressure).HasColumnName("VitalSigns_SystolicBloodPressure");
            vitals.Property(v => v.DiastolicBloodPressure).HasColumnName("VitalSigns_DiastolicBloodPressure");
            vitals.Property(v => v.HeartRate).HasColumnName("VitalSigns_HeartRate");
            vitals.Property(v => v.RespiratoryRate).HasColumnName("VitalSigns_RespiratoryRate");
            vitals.Property(v => v.OxygenSaturation).HasColumnName("VitalSigns_OxygenSaturation");
            vitals.Property(v => v.WeightKg).HasColumnName("VitalSigns_WeightKg").HasColumnType("numeric");
            vitals.Property(v => v.HeightCm).HasColumnName("VitalSigns_HeightCm").HasColumnType("numeric");
        });
        builder.Navigation(c => c.VitalSigns).IsRequired(false);

        builder.OwnsMany(c => c.Notes, note =>
        {
            note.ToTable("ClinicalNotes");
            note.HasKey(n => n.Id);
            note.Property(n => n.Id).ValueGeneratedNever();
            note.WithOwner().HasForeignKey("ClinicalRecordId");
            note.Property(n => n.AuthorId).IsRequired().HasColumnName("AuthorId");
            note.Property(n => n.Content).IsRequired().HasMaxLength(10000);
            note.Property(n => n.CreatedAt).IsRequired();
        });

        builder.Navigation(c => c.Notes).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(c => c.PatientId).HasDatabaseName("IX_ClinicalRecords_PatientId");
        builder.HasIndex(c => c.HealthcareProfessionalId)
            .HasDatabaseName("IX_ClinicalRecords_HealthcareProfessionalId");
        builder.HasIndex(c => c.AppointmentId).HasDatabaseName("IX_ClinicalRecords_AppointmentId");
    }
}
