using HospitalManagement.Domain.Billing.Aggregates;
using HospitalManagement.Domain.Billing.Entities;
using HospitalManagement.Domain.Billing.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HospitalManagement.Infrastructure.Persistence.Configurations.Billing;

internal sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices");

        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).ValueGeneratedNever();

        builder.Property(i => i.PatientId).IsRequired().HasColumnName("PatientId");
        builder.Property(i => i.AppointmentId).HasColumnName("AppointmentId");
        builder.Property(i => i.InvoiceNumber).IsRequired().HasMaxLength(50);
        builder.Property(i => i.Currency).IsRequired().HasMaxLength(3);
        builder.Property(i => i.Status).IsRequired().HasStringEnumConversion();
        builder.Property(i => i.DueAt).IsRequired();
        builder.Property(i => i.CreatedAt).IsRequired();
        builder.Property(i => i.UpdatedAt).IsRequired();
        builder.Property(i => i.IssuedAt);

        builder.OwnsOne(i => i.AmountPaid, money =>
        {
            money.Property(m => m.Amount).HasColumnName("AmountPaid_Amount").HasColumnType("numeric(18,2)").IsRequired();
            money.Property(m => m.Currency).HasColumnName("AmountPaid_Currency").HasMaxLength(3).IsRequired();
        });

        // _total is domain state maintained by RecalculateTotal(). It is persisted so a
        // reloaded aggregate has the same state; the derived Total/Balance properties are not columns.
        builder.OwnsOne(typeof(Money), "_total", money =>
        {
            money.Property(nameof(Money.Amount)).HasColumnName("Total_Amount").HasColumnType("numeric(18,2)").IsRequired();
            money.Property(nameof(Money.Currency)).HasColumnName("Total_Currency").HasMaxLength(3).IsRequired();
        });
        builder.Navigation("_total").IsRequired();

        // Derived values are never mapped as columns.
        builder.Ignore(i => i.Total);
        builder.Ignore(i => i.Balance);

        builder.OwnsMany(i => i.LineItems, line =>
        {
            line.ToTable("InvoiceLineItems");
            line.HasKey(l => l.Id);
            line.Property(l => l.Id).ValueGeneratedNever();
            line.WithOwner().HasForeignKey("InvoiceId");
            line.Property(l => l.Description).IsRequired().HasMaxLength(250);
            line.Property(l => l.Quantity).IsRequired();
            line.OwnsOne(l => l.UnitPrice, money =>
            {
                money.Property(m => m.Amount).HasColumnName("UnitPrice_Amount").HasColumnType("numeric(18,2)").IsRequired();
                money.Property(m => m.Currency).HasColumnName("UnitPrice_Currency").HasMaxLength(3).IsRequired();
            });
            // Total is computed from UnitPrice and Quantity.
            line.Ignore(l => l.Total);
        });

        builder.Navigation(i => i.LineItems).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(i => i.PatientId).HasDatabaseName("IX_Invoices_PatientId");
        builder.HasIndex(i => i.Status).HasDatabaseName("IX_Invoices_Status");
    }
}
