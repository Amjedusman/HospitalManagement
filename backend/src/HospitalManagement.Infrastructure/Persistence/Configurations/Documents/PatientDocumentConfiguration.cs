using HospitalManagement.Domain.Documents.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.Documents;

internal sealed class PatientDocumentConfiguration : IEntityTypeConfiguration<PatientDocument>
{
    public void Configure(EntityTypeBuilder<PatientDocument> builder)
    {
        builder.ToTable("PatientDocuments");

        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).ValueGeneratedNever();

        builder.Property(d => d.PatientId).IsRequired().HasColumnName("PatientId");
        builder.Property(d => d.FileName).IsRequired().HasMaxLength(255);
        builder.Property(d => d.DocumentType).IsRequired().HasStringEnumConversion();
        builder.Property(d => d.StorageReference).IsRequired().HasMaxLength(500);
        builder.Property(d => d.Description).HasMaxLength(1000);
        builder.Property(d => d.Status).IsRequired().HasStringEnumConversion();
        builder.Property(d => d.UploadedAt).IsRequired();
        builder.Property(d => d.UpdatedAt).IsRequired();

        builder.OwnsOne(d => d.Metadata, metadata =>
        {
            metadata.Property(m => m.ContentType).HasColumnName("Metadata_ContentType").HasMaxLength(100).IsRequired();
            metadata.Property(m => m.FileSizeBytes).HasColumnName("Metadata_FileSizeBytes").IsRequired();
            metadata.Property(m => m.Checksum).HasColumnName("Metadata_Checksum").HasMaxLength(128);
        });

        builder.HasIndex(d => new { d.PatientId, d.Status })
            .HasDatabaseName("IX_PatientDocuments_PatientId_Status");
    }
}
