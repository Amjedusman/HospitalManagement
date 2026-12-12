using HospitalManagement.Domain.Billing.Entities;
using HospitalManagement.Domain.Billing.Enums;
using HospitalManagement.Domain.Billing.Exceptions;
using HospitalManagement.Domain.Billing.Rules;
using HospitalManagement.Domain.Billing.ValueObjects;

namespace HospitalManagement.Domain.Billing.Aggregates;

public sealed class Invoice
{
    public Guid Id { get; private set; }
    public Guid PatientId { get; private set; }
    public Guid? AppointmentId { get; private set; }
    public string InvoiceNumber { get; private set; } = null!;
    public string Currency { get; private set; } = null!;
    public InvoiceStatus Status { get; private set; }
    public DateTimeOffset DueAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? IssuedAt { get; private set; }
    public Money AmountPaid { get; private set; } = null!;

    private readonly List<InvoiceLineItem> _lineItems = new();
    private Money _total = null!;

    public IReadOnlyCollection<InvoiceLineItem> LineItems => _lineItems.AsReadOnly();
    public Money Total => _total;
    public Money Balance => Total.Subtract(AmountPaid);

    private Invoice()
    {
    }

    public Invoice(
        Guid patientId,
        string invoiceNumber,
        string currency,
        DateTimeOffset dueAt,
        Guid? appointmentId = null)
    {
        if (patientId == Guid.Empty)
        {
            throw new BillingDomainException("Patient id is required.");
        }

        if (appointmentId == Guid.Empty)
        {
            throw new BillingDomainException("Appointment id cannot be empty.");
        }

        if (dueAt == default)
        {
            throw new BillingDomainException("Invoice due date is required.");
        }

        if (string.IsNullOrWhiteSpace(invoiceNumber))
        {
            throw new BillingDomainException("Invoice number is required.");
        }

        var trimmedNumber = invoiceNumber.Trim();
        if (trimmedNumber.Length > 50)
        {
            throw new BillingDomainException("Invoice number cannot exceed 50 characters.");
        }

        // Validates the currency through the Money value object.
        var zero = Money.Zero(currency);

        Id = Guid.NewGuid();
        PatientId = patientId;
        AppointmentId = appointmentId;
        InvoiceNumber = trimmedNumber;
        Currency = zero.Currency;
        Status = InvoiceStatus.Draft;
        DueAt = dueAt;
        AmountPaid = zero;
        _total = zero;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void AddLineItem(string description, int quantity, Money unitPrice)
    {
        if (Status != InvoiceStatus.Draft)
        {
            throw new BillingDomainException("Line items can only be added to a draft invoice.");
        }

        if (unitPrice is null)
        {
            throw new ArgumentNullException(nameof(unitPrice));
        }

        if (!string.Equals(unitPrice.Currency, Currency, StringComparison.Ordinal))
        {
            throw new BillingDomainException("Line item currency must match the invoice currency.");
        }

        _lineItems.Add(new InvoiceLineItem(description, quantity, unitPrice));
        RecalculateTotal();
        Touch();
    }

    public void RemoveLineItem(Guid lineItemId)
    {
        if (Status != InvoiceStatus.Draft)
        {
            throw new BillingDomainException("Line items can only be removed from a draft invoice.");
        }

        var lineItem = _lineItems.FirstOrDefault(i => i.Id == lineItemId);
        if (lineItem is null)
        {
            throw new BillingDomainException("Line item is not part of this invoice.");
        }

        _lineItems.Remove(lineItem);
        RecalculateTotal();
        Touch();
    }

    public void Issue()
    {
        InvoicePaymentRule.EnsureCanIssue(this);

        Status = InvoiceStatus.Issued;
        IssuedAt = DateTimeOffset.UtcNow;
        Touch();
    }

    public void ApplyPayment(Money amount)
    {
        InvoicePaymentRule.EnsureCanAcceptPayment(this, amount);

        AmountPaid = AmountPaid.Add(amount);
        Status = Balance.Amount == 0 ? InvoiceStatus.Paid : InvoiceStatus.PartiallyPaid;
        Touch();
    }

    public void MarkOverdue()
    {
        if (Status is not (InvoiceStatus.Issued or InvoiceStatus.PartiallyPaid))
        {
            throw new BillingDomainException("Only an issued or partially paid invoice can become overdue.");
        }

        if (DueAt >= DateTimeOffset.UtcNow)
        {
            throw new BillingDomainException("The invoice is not overdue yet.");
        }

        Status = InvoiceStatus.Overdue;
        Touch();
    }

    public void Void(string reason)
    {
        if (Status is not (InvoiceStatus.Draft or InvoiceStatus.Issued))
        {
            throw new BillingDomainException("Only a draft or issued invoice can be voided.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new BillingDomainException("A void reason is required.");
        }

        Status = InvoiceStatus.Void;
        Touch();
    }

    private void RecalculateTotal()
    {
        if (_lineItems.Count == 0)
        {
            _total = Money.Zero(Currency);
            return;
        }

        _total = _lineItems
            .Select(i => i.Total)
            .Aggregate((left, right) => left.Add(right));
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
