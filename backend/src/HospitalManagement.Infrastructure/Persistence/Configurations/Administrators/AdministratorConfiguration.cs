using HospitalManagement.Domain.Administrators.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.Administrators;

internal sealed class AdministratorConfiguration : IEntityTypeConfiguration<Administrator>
{
    public void Configure(EntityTypeBuilder<Administrator> builder)
    {
        builder.ToTable("Administrators");

        // Identifier is created by the domain constructor.
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        builder.Property(a => a.UserAccountId).IsRequired().HasColumnName("UserAccountId");
        builder.Property(a => a.FirstName).IsRequired().HasMaxLength(100);
        builder.Property(a => a.LastName).IsRequired().HasMaxLength(100);
        builder.Property(a => a.CreatedAt).IsRequired();

        // Scalar reference to the separate account aggregate; no navigation/FK is modeled.
        builder.HasIndex(a => a.UserAccountId).HasDatabaseName("IX_Administrators_UserAccountId");
    }
}
