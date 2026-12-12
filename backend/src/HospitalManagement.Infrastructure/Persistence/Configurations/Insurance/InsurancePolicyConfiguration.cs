using HospitalManagement.Domain.Insurance.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.Insurance;

internal sealed class InsurancePolicyConfiguration : IEntityTypeConfiguration<InsurancePolicy>
{
    public void Configure(EntityTypeBuilder<InsurancePolicy> builder)
    {
        builder.ToTable("InsurancePolicies");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.PatientId).IsRequired().HasColumnName("PatientId");
        builder.Property(p => p.ProviderName).IsRequired().HasMaxLength(150);
        builder.Property(p => p.PolicyNumber).IsRequired().HasMaxLength(100);
        builder.Property(p => p.GroupNumber).HasMaxLength(100);
        builder.Property(p => p.EffectiveFrom).IsRequired().HasColumnType("date");
        builder.Property(p => p.EffectiveTo).HasColumnType("date");
        builder.Property(p => p.Status).IsRequired().HasStringEnumConversion();
        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.UpdatedAt).IsRequired();

        builder.OwnsOne(p => p.Coverage, coverage =>
        {
            // Domain does not round the percentage; unconstrained numeric preserves it.
            coverage.Property(c => c.CoveragePercentage)
                .HasColumnName("Coverage_Percentage")
                .HasColumnType("numeric")
                .IsRequired();
            coverage.Property(c => c.CopayAmount)
                .HasColumnName("Coverage_CopayAmount")
                .HasColumnType("numeric(18,2)")
                .IsRequired();
            coverage.Property(c => c.Currency).HasColumnName("Coverage_Currency").HasMaxLength(3).IsRequired();
        });

        builder.OwnsMany(p => p.Verifications, verification =>
        {
            verification.ToTable("InsuranceVerifications");
            verification.HasKey(v => v.Id);
            verification.Property(v => v.Id).ValueGeneratedNever();
            verification.WithOwner().HasForeignKey("InsurancePolicyId");
            verification.Property(v => v.RequestedAt).IsRequired();
            verification.Property(v => v.Status).IsRequired().HasStringEnumConversion();
            verification.Property(v => v.VerifiedAt);
            verification.Property(v => v.Notes).HasMaxLength(2000);
        });

        builder.Navigation(p => p.Verifications).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(p => p.PatientId).HasDatabaseName("IX_InsurancePolicies_PatientId");
        builder.HasIndex(p => p.Status).HasDatabaseName("IX_InsurancePolicies_Status");
    }
}
