using HospitalManagement.Domain.Billing.ValueObjects;
using HospitalManagement.Domain.Payments.Aggregates;
using HospitalManagement.Domain.Payments.Enums;
using HospitalManagement.Domain.Payments.Exceptions;

namespace HospitalManagement.Domain.Payments.Rules;

public static class PaymentAmountRule
{
    public static void EnsurePositive(Money amount)
    {
        if (amount is null)
        {
            throw new ArgumentNullException(nameof(amount));
        }

        if (amount.Amount <= 0)
        {
            throw new PaymentDomainException("Payment amount must be greater than zero.");
        }
    }

    public static void EnsureRefundable(Payment payment, Money amount)
    {
        if (payment is null)
        {
            throw new ArgumentNullException(nameof(payment));
        }

        if (amount is null)
        {
            throw new ArgumentNullException(nameof(amount));
        }

        if (payment.Status is not (PaymentStatus.Completed or PaymentStatus.PartiallyRefunded))
        {
            throw new PaymentDomainException("Only a completed payment can be refunded.");
        }

        if (!string.Equals(payment.Amount.Currency, amount.Currency, StringComparison.Ordinal))
        {
            throw new PaymentDomainException("Refund currency must match the payment currency.");
        }

        if (amount.Amount <= 0)
        {
            throw new PaymentDomainException("Refund amount must be greater than zero.");
        }

        if (amount.Amount > payment.RefundableAmount.Amount)
        {
            throw new PaymentDomainException("Refund amount cannot exceed the refundable amount.");
        }
    }
}
