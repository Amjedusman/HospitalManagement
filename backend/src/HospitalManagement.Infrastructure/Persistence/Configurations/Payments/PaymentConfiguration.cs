using HospitalManagement.Domain.Billing.ValueObjects;
using HospitalManagement.Domain.Payments.Aggregates;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.Payments;

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        // Invoice is a separate aggregate; this is only a scalar reference.
        builder.Property(p => p.InvoiceId).IsRequired().HasColumnName("InvoiceId");
        builder.Property(p => p.PatientId).IsRequired().HasColumnName("PatientId");
        builder.Property(p => p.Method).IsRequired().HasStringEnumConversion();
        builder.Property(p => p.Status).IsRequired().HasStringEnumConversion();
        builder.Property(p => p.Reference);
        builder.Property(p => p.CreatedAt).IsRequired();
        builder.Property(p => p.UpdatedAt).IsRequired();
        builder.Property(p => p.CompletedAt);
        builder.Property(p => p.FailureReason);

        builder.OwnsOne(p => p.Amount, money =>
        {
            money.Property(m => m.Amount).HasColumnName("Amount_Amount").HasColumnType("numeric(18,2)").IsRequired();
            money.Property(m => m.Currency).HasColumnName("Amount_Currency").HasMaxLength(3).IsRequired();
        });

        builder.OwnsMany(p => p.Refunds, refund =>
        {
            refund.ToTable("Refunds");
            refund.HasKey(r => r.Id);
            refund.Property(r => r.Id).ValueGeneratedNever();
            refund.WithOwner().HasForeignKey("PaymentId");
            refund.OwnsOne(r => r.Amount, money =>
            {
                money.Property(m => m.Amount).HasColumnName("Amount_Amount").HasColumnType("numeric(18,2)").IsRequired();
                money.Property(m => m.Currency).HasColumnName("Amount_Currency").HasMaxLength(3).IsRequired();
            });
            refund.Property(r => r.Reason).IsRequired();
            refund.Property(r => r.RefundedAt).IsRequired();
        });

        builder.Navigation(p => p.Refunds).UsePropertyAccessMode(PropertyAccessMode.Field);

        // RefundedAmount and RefundableAmount are derived from the owned refund collection.
        builder.Ignore(p => p.RefundedAmount);
        builder.Ignore(p => p.RefundableAmount);

        builder.HasIndex(p => p.InvoiceId).HasDatabaseName("IX_Payments_InvoiceId");
        builder.HasIndex(p => p.PatientId).HasDatabaseName("IX_Payments_PatientId");
        builder.HasIndex(p => p.Status).HasDatabaseName("IX_Payments_Status");
    }
}
