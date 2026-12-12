using HospitalManagement.Domain.Billing.ValueObjects;
using HospitalManagement.Domain.Payments.Entities;
using HospitalManagement.Domain.Payments.Enums;
using HospitalManagement.Domain.Payments.Exceptions;
using HospitalManagement.Domain.Payments.Rules;

namespace HospitalManagement.Domain.Payments.Aggregates;

public sealed class Payment
{
    public Guid Id { get; private set; }
    public Guid InvoiceId { get; private set; }
    public Guid PatientId { get; private set; }
    public Money Amount { get; private set; } = null!;
    public PaymentMethod Method { get; private set; }
    public PaymentStatus Status { get; private set; }
    public string? Reference { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public string? FailureReason { get; private set; }

    private readonly List<Refund> _refunds = new();

    public IReadOnlyCollection<Refund> Refunds => _refunds.AsReadOnly();

    public Money RefundedAmount =>
        _refunds.Count == 0
            ? Money.Zero(Amount.Currency)
            : _refunds.Select(r => r.Amount).Aggregate((left, right) => left.Add(right));

    public Money RefundableAmount => Amount.Subtract(RefundedAmount);

    private Payment()
    {
    }

    public Payment(Guid invoiceId, Guid patientId, Money amount, PaymentMethod method, string? reference = null)
    {
        if (invoiceId == Guid.Empty)
        {
            throw new PaymentDomainException("Invoice id is required.");
        }

        if (patientId == Guid.Empty)
        {
            throw new PaymentDomainException("Patient id is required.");
        }

        PaymentAmountRule.EnsurePositive(amount);

        if (!Enum.IsDefined(method))
        {
            throw new PaymentDomainException("Payment method is not valid.");
        }

        Id = Guid.NewGuid();
        InvoiceId = invoiceId;
        PatientId = patientId;
        Amount = amount;
        Method = method;
        Reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
        Status = PaymentStatus.Pending;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void MarkCompleted(string? reference = null)
    {
        if (Status != PaymentStatus.Pending)
        {
            throw new PaymentDomainException("Only a pending payment can be completed.");
        }

        Status = PaymentStatus.Completed;
        CompletedAt = DateTimeOffset.UtcNow;
        if (!string.IsNullOrWhiteSpace(reference))
        {
            Reference = reference.Trim();
        }

        Touch();
    }

    public void MarkFailed(string reason)
    {
        if (Status != PaymentStatus.Pending)
        {
            throw new PaymentDomainException("Only a pending payment can fail.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new PaymentDomainException("A failure reason is required.");
        }

        Status = PaymentStatus.Failed;
        FailureReason = reason.Trim();
        Touch();
    }

    public void Refund(Money amount, string reason)
    {
        PaymentAmountRule.EnsureRefundable(this, amount);

        _refunds.Add(new Refund(amount, reason));
        Status = RefundableAmount.Amount == 0
            ? PaymentStatus.Refunded
            : PaymentStatus.PartiallyRefunded;
        Touch();
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
