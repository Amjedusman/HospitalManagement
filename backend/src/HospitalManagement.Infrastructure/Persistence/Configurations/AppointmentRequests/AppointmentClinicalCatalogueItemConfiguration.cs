using HospitalManagement.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.AppointmentRequests;

internal sealed class AppointmentClinicalCatalogueItemConfiguration : IEntityTypeConfiguration<AppointmentClinicalCatalogueItem>
{
    public void Configure(EntityTypeBuilder<AppointmentClinicalCatalogueItem> builder)
    {
        builder.ToTable("AppointmentClinicalCatalogueItems");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property(item => item.Category).HasStringEnumConversion();
        builder.Property(item => item.CanonicalName).HasMaxLength(200).IsRequired();
        builder.Property(item => item.NormalizedCanonicalName).HasMaxLength(200).IsRequired();
        builder.Property(item => item.DisplayName).HasMaxLength(200).IsRequired();
        builder.Property(item => item.Description).HasMaxLength(500);
        builder.HasIndex(item => new { item.Category, item.NormalizedCanonicalName })
            .IsUnique().HasDatabaseName("IX_AppointmentClinicalCatalogueItems_Category_CanonicalName");
        builder.HasIndex(item => new { item.Category, item.IsActive, item.SortOrder, item.DisplayName, item.Id })
            .HasDatabaseName("IX_AppointmentClinicalCatalogueItems_SearchOrder");
    }
}
