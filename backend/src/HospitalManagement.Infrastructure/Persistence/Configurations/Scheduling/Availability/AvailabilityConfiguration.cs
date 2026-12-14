using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using HospitalManagement.Domain.Scheduling.Facilities.Aggregates;
using AvailabilityAggregate = HospitalManagement.Domain.Scheduling.Availability.Aggregates.Availability;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.Scheduling.Availability;

internal sealed class AvailabilityConfiguration : IEntityTypeConfiguration<AvailabilityAggregate>
{
    public void Configure(EntityTypeBuilder<AvailabilityAggregate> builder)
    {
        builder.ToTable("Availability");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        // ResourceType/ResourceId form a generic reference to Doctor/Nurse/Room,
        // deliberately not a polymorphic foreign key.
        builder.Property(a => a.ResourceType).IsRequired().HasStringEnumConversion();
        builder.Property(a => a.ResourceId).IsRequired().HasColumnName("ResourceId");
        builder.HasOne<Facility>().WithMany().HasForeignKey(a => a.FacilityId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(a => new { a.FacilityId, a.ResourceType, a.ResourceId, a.Start, a.End })
            .HasDatabaseName("IX_Availability_Facility_Resource_Interval");
        builder.Property(a => a.Date).HasColumnType("date").IsRequired();
        builder.Property(a => a.IsSeeded).IsRequired();
        builder.HasIndex(a => new { a.FacilityId, a.ResourceType, a.ResourceId, a.Start, a.End }, "UX_Availability_SeededSlot")
            .IsUnique().HasFilter("\"IsSeeded\"");
        builder.Property(a => a.Start).IsRequired();
        builder.Property(a => a.End).IsRequired();
        builder.Property(a => a.Status).IsRequired().HasStringEnumConversion();
        builder.Property(a => a.BookedAppointmentId).HasColumnName("BookedAppointmentId");
        builder.Property(a => a.CreatedAt).IsRequired();
        builder.Property(a => a.UpdatedAt).IsRequired();

        builder.HasIndex(a => new { a.ResourceType, a.ResourceId, a.Start, a.End, a.Status })
            .HasDatabaseName("IX_Availability_Resource_Start_End_Status");
        builder.HasIndex(a => a.BookedAppointmentId)
            .HasDatabaseName("IX_Availability_BookedAppointmentId");
    }
}
