using HospitalManagement.Domain.RefillRequests.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.RefillRequests;

internal sealed class RefillRequestConfiguration : IEntityTypeConfiguration<RefillRequest>
{
    public void Configure(EntityTypeBuilder<RefillRequest> builder)
    {
        builder.ToTable("RefillRequests");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.MedicationId).IsRequired().HasColumnName("MedicationId");
        builder.Property(r => r.PatientId).IsRequired().HasColumnName("PatientId");
        builder.Property(r => r.RequestedAt).IsRequired();
        builder.Property(r => r.Status).IsRequired().HasStringEnumConversion();
        builder.Property(r => r.ReviewedBy).HasColumnName("ReviewedBy");
        builder.Property(r => r.ReviewedAt);
        builder.Property(r => r.Notes).HasMaxLength(1000);
        builder.Property(r => r.DispensedAt);
        builder.Property(r => r.UpdatedAt).IsRequired();

        builder.HasIndex(r => r.MedicationId).HasDatabaseName("IX_RefillRequests_MedicationId");
        builder.HasIndex(r => new { r.PatientId, r.Status, r.RequestedAt })
            .HasDatabaseName("IX_RefillRequests_Patient_Status_RequestedAt");
    }
}
