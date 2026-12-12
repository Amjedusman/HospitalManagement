using HospitalManagement.Domain.Scheduling.Rooms.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.Scheduling.Rooms;

internal sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("Rooms");

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.FacilityId).IsRequired().HasColumnName("FacilityId");
        builder.Property(r => r.Name).IsRequired().HasMaxLength(100);
        builder.Property(r => r.RoomType).IsRequired().HasStringEnumConversion();
        builder.Property(r => r.Capacity).IsRequired();
        builder.Property(r => r.IsActive).IsRequired();
        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.UpdatedAt).IsRequired();

        builder.OwnsMany(r => r.ResourceRequirements, requirement =>
        {
            requirement.ToTable("RoomResourceRequirements");
            requirement.Property("Id").ValueGeneratedOnAdd();
            requirement.HasKey("Id");
            requirement.WithOwner().HasForeignKey("RoomId");
            requirement.Property(req => req.Name).HasColumnName("Name").HasMaxLength(100).IsRequired();
            requirement.Property(req => req.Quantity).HasColumnName("Quantity").IsRequired();
            requirement.Property(req => req.IsMandatory).HasColumnName("IsMandatory").IsRequired();
        });

        builder.Navigation(r => r.ResourceRequirements).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(r => r.FacilityId).HasDatabaseName("IX_Rooms_FacilityId");
    }
}
