using HospitalManagement.Domain.Billing.Aggregates;
using HospitalManagement.Domain.Billing.Enums;
using HospitalManagement.Domain.Billing.Exceptions;
using HospitalManagement.Domain.Billing.ValueObjects;

namespace HospitalManagement.Domain.Billing.Rules;

public static class InvoicePaymentRule
{
    public static void EnsureCanIssue(Invoice invoice)
    {
        if (invoice is null)
        {
            throw new ArgumentNullException(nameof(invoice));
        }

        if (invoice.Status != InvoiceStatus.Draft)
        {
            throw new BillingDomainException("Only a draft invoice can be issued.");
        }

        if (invoice.LineItems.Count == 0)
        {
            throw new BillingDomainException("An invoice must have at least one line item before it can be issued.");
        }

        if (invoice.Total.Amount <= 0)
        {
            throw new BillingDomainException("An invoice total must be greater than zero before it can be issued.");
        }
    }

    public static void EnsureCanAcceptPayment(Invoice invoice, Money amount)
    {
        if (invoice is null)
        {
            throw new ArgumentNullException(nameof(invoice));
        }

        if (amount is null)
        {
            throw new ArgumentNullException(nameof(amount));
        }

        if (invoice.Status is not (InvoiceStatus.Issued or InvoiceStatus.PartiallyPaid or InvoiceStatus.Overdue))
        {
            throw new BillingDomainException("The invoice cannot accept a payment in its current state.");
        }

        if (!string.Equals(invoice.Currency, amount.Currency, StringComparison.Ordinal))
        {
            throw new BillingDomainException("Payment currency must match the invoice currency.");
        }

        if (amount.Amount <= 0)
        {
            throw new BillingDomainException("Payment amount must be greater than zero.");
        }

        if (amount.Amount > invoice.Balance.Amount)
        {
            throw new BillingDomainException("Payment amount cannot exceed the outstanding balance.");
        }
    }
}
