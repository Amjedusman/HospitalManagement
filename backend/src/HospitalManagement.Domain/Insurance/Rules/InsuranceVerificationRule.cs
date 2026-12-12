using HospitalManagement.Domain.Insurance.Aggregates;
using HospitalManagement.Domain.Insurance.Enums;
using HospitalManagement.Domain.Insurance.Exceptions;

namespace HospitalManagement.Domain.Insurance.Rules;

public static class InsuranceVerificationRule
{
    public static void EnsureCanRequestVerification(InsurancePolicy policy, DateOnly today)
    {
        if (policy is null)
        {
            throw new ArgumentNullException(nameof(policy));
        }

        if (policy.Status == InsuranceVerificationStatus.Pending)
        {
            throw new InsuranceDomainException("An insurance verification is already pending.");
        }

        if (policy.Status == InsuranceVerificationStatus.Verified)
        {
            throw new InsuranceDomainException("The insurance policy is already verified.");
        }

        if (policy.EffectiveFrom > today)
        {
            throw new InsuranceDomainException("The insurance policy is not yet effective.");
        }

        if (policy.EffectiveTo.HasValue && policy.EffectiveTo.Value < today)
        {
            throw new InsuranceDomainException("The insurance policy has expired.");
        }
    }
}
