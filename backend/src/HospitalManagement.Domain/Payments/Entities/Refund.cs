using HospitalManagement.Domain.Billing.ValueObjects;
using HospitalManagement.Domain.Payments.Exceptions;

namespace HospitalManagement.Domain.Payments.Entities;

public sealed class Refund
{
    public Guid Id { get; private set; }
    public Money Amount { get; private set; } = null!;
    public string Reason { get; private set; } = null!;
    public DateTimeOffset RefundedAt { get; private set; }

    private Refund()
    {
    }

    internal Refund(Money amount, string reason)
    {
        if (amount is null)
        {
            throw new ArgumentNullException(nameof(amount));
        }

        if (amount.Amount <= 0)
        {
            throw new PaymentDomainException("Refund amount must be greater than zero.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new PaymentDomainException("Refund reason is required.");
        }

        Id = Guid.NewGuid();
        Amount = amount;
        Reason = reason.Trim();
        RefundedAt = DateTimeOffset.UtcNow;
    }
}
