using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
// using UserAccountEntity = HospitalManagement.Domain.UserAccounts.Aggregates.UserAccount;
using HospitalManagement.Domain.UserAccounts.Aggregates;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.UserAccounts;

/// <summary>
/// Maps the tracked UserAccount type under UserAccounts/Aggregates. The duplicate
/// type in UserAccounts/Entities is explicitly ignored by the DbContext; the domain
/// owns no aggregate relationship for this entity, so no DbSet or cross-aggregate FK is added.
/// </summary>
internal sealed class UserAccountConfiguration : IEntityTypeConfiguration<UserAccount>
{
    public void Configure(EntityTypeBuilder<UserAccount> builder)
    {
        builder.ToTable("UserAccounts");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();

        builder.OwnsOne(a => a.Email, email =>
        {
            email.Property(e => e.Value).HasColumnName("Email_Value").HasMaxLength(254).IsRequired();
            email.HasIndex(e => e.Value).IsUnique().HasDatabaseName("IX_UserAccounts_Email_Value");
        });

        // Map the underlying hash value only. EmailAddress/PasswordHash ToString() is never used as a converter.
        builder.OwnsOne(a => a.PasswordHash, passwordHash =>
            passwordHash.Property(p => p.Value).HasColumnName("PasswordHash_Value").HasMaxLength(512).IsRequired());

        builder.Property(a => a.Role).IsRequired().HasStringEnumConversion();
        builder.Property(a => a.IsActive).IsRequired();
        builder.Property(a => a.CreatedAt).IsRequired();
        builder.Property(a => a.UpdatedAt).IsRequired();

        // Lookup index on the owned email value is defined above. Uniqueness is not
        // an approved business rule, so the index is deliberately non-unique.
    }
}
