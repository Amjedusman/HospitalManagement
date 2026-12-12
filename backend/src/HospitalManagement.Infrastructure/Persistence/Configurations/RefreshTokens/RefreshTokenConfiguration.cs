
using HospitalManagement.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.RefreshTokens;

internal sealed class RefreshTokenConfiguration
    : IEntityTypeConfiguration<RefreshTokenRecord>
{
    public void Configure(EntityTypeBuilder<RefreshTokenRecord> builder)
    {
        builder.ToTable("RefreshTokens");

        builder.HasKey(token => token.Id);

        builder.Property(token => token.Id)
            .ValueGeneratedNever();

        builder.Property(token => token.UserAccountId)
            .IsRequired();

        builder.Property(token => token.FamilyId)
            .IsRequired();

        builder.Property(token => token.TokenHash)
            .HasMaxLength(64)
            .IsRequired();

        builder.Property(token => token.CreatedAt)
            .IsRequired();

        builder.Property(token => token.ExpiresAt)
            .IsRequired();

        builder.Property(token => token.RevokedAt);

        builder.Property(token => token.ReplacedByTokenHash)
            .HasMaxLength(64);

        // A token hash must identify exactly one record.
        builder.HasIndex(token => token.TokenHash)
            .IsUnique()
            .HasDatabaseName("IX_RefreshTokens_TokenHash");

        // Useful when retrieving a user's refresh tokens.
        builder.HasIndex(token => token.UserAccountId)
            .HasDatabaseName("IX_RefreshTokens_UserAccountId");

        // Useful when checking or revoking a token family.
        builder.HasIndex(token => new
            {
                token.FamilyId,
                token.RevokedAt
            })
            .HasDatabaseName("IX_RefreshTokens_FamilyId_RevokedAt");
    }
}
