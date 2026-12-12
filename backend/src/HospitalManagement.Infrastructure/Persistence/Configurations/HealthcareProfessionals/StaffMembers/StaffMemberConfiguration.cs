using HospitalManagement.Domain.HealthcareProfessionals.StaffMembers.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.HealthcareProfessionals.StaffMembers;

internal sealed class StaffMemberConfiguration : IEntityTypeConfiguration<StaffMember>
{
    public void Configure(EntityTypeBuilder<StaffMember> builder)
    {
        builder.ToTable("StaffMembers");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).ValueGeneratedNever();

        builder.Property(s => s.UserAccountId).IsRequired().HasColumnName("UserAccountId");
        builder.Property(s => s.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(s => s.LastName).IsRequired().HasMaxLength(100);
        builder.Property(s => s.StaffRole).IsRequired().HasStringEnumConversion();
        builder.Property(s => s.CreatedAt).IsRequired();

        // StaffAction is a policy input, not a persisted property of the aggregate.
        builder.HasIndex(s => s.UserAccountId).HasDatabaseName("IX_StaffMembers_UserAccountId");
    }
}
