using HospitalManagement.Domain.Billing.Exceptions;
using HospitalManagement.Domain.Billing.ValueObjects;

namespace HospitalManagement.Domain.Billing.Entities;

public sealed class InvoiceLineItem
{
    public Guid Id { get; private set; }
    public string Description { get; private set; } = null!;
    public int Quantity { get; private set; }
    public Money UnitPrice { get; private set; } = null!;

    public Money Total => UnitPrice.Multiply(Quantity);

    private InvoiceLineItem()
    {
    }

    internal InvoiceLineItem(string description, int quantity, Money unitPrice)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            throw new BillingDomainException("Line item description is required.");
        }

        var trimmed = description.Trim();
        if (trimmed.Length > 250)
        {
            throw new BillingDomainException("Line item description cannot exceed 250 characters.");
        }

        if (quantity <= 0)
        {
            throw new BillingDomainException("Line item quantity must be greater than zero.");
        }

        Id = Guid.NewGuid();
        Description = trimmed;
        Quantity = quantity;
        UnitPrice = unitPrice ?? throw new ArgumentNullException(nameof(unitPrice));
    }
}
