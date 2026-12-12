using HospitalManagement.Domain.Scheduling.Facilities.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.Scheduling.Facilities;

internal sealed class FacilityConfiguration : IEntityTypeConfiguration<Facility>
{
    public void Configure(EntityTypeBuilder<Facility> builder)
    {
        builder.ToTable("Facilities");

        builder.HasKey(f => f.Id);
        builder.Property(f => f.Id).ValueGeneratedNever();

        builder.Property(f => f.Name).IsRequired().HasMaxLength(150);
        builder.Property(f => f.TimeZoneId).HasMaxLength(128);
        builder.Property(f => f.CreatedAt).IsRequired();
        builder.Property(f => f.UpdatedAt).IsRequired();

        builder.OwnsOne(f => f.Address, address =>
        {
            address.Property(a => a.Street).HasColumnName("Address_Street").HasMaxLength(200).IsRequired();
            address.Property(a => a.City).HasColumnName("Address_City").HasMaxLength(100).IsRequired();
            address.Property(a => a.State).HasColumnName("Address_State").HasMaxLength(100).IsRequired();
            address.Property(a => a.PostalCode).HasColumnName("Address_PostalCode").HasMaxLength(20).IsRequired();
            address.Property(a => a.Country).HasColumnName("Address_Country").HasMaxLength(100).IsRequired();
        });

        // Nested value objects are converted to scalar columns so the Contact
        // constructor can be bound by EF.
        builder.OwnsOne(f => f.Contact, contact =>
        {
            contact.Property(c => c.PhoneNumber).HasConversion(ValueObjectConverters.PhoneNumber)
                .HasColumnName("ContactPhone").HasMaxLength(20).IsRequired();
            contact.Property(c => c.Email).HasConversion(ValueObjectConverters.NullableEmailAddress)
                .HasColumnName("ContactEmail").HasMaxLength(254).IsRequired(false);
        });
    }
}
