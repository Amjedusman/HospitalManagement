using HospitalManagement.Domain.Insurance.Entities;
using HospitalManagement.Domain.Insurance.Enums;
using HospitalManagement.Domain.Insurance.Exceptions;
using HospitalManagement.Domain.Insurance.Rules;
using HospitalManagement.Domain.Insurance.ValueObjects;

namespace HospitalManagement.Domain.Insurance.Aggregates;

public sealed class InsurancePolicy
{
    public Guid Id { get; private set; }
    public Guid PatientId { get; private set; }
    public string ProviderName { get; private set; } = null!;
    public string PolicyNumber { get; private set; } = null!;
    public string? GroupNumber { get; private set; }
    public InsuranceCoverage Coverage { get; private set; } = null!;
    public DateOnly EffectiveFrom { get; private set; }
    public DateOnly? EffectiveTo { get; private set; }
    public InsuranceVerificationStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private readonly List<InsuranceVerification> _verifications = new();

    public IReadOnlyCollection<InsuranceVerification> Verifications => _verifications.AsReadOnly();

    private InsurancePolicy()
    {
    }

    public InsurancePolicy(
        Guid patientId,
        string providerName,
        string policyNumber,
        InsuranceCoverage coverage,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo = null,
        string? groupNumber = null)
    {
        if (patientId == Guid.Empty)
        {
            throw new InsuranceDomainException("Patient id is required.");
        }

        ValidateEffectivePeriod(effectiveFrom, effectiveTo);

        PatientId = patientId;
        ProviderName = Require(providerName, nameof(providerName), 150);
        PolicyNumber = Require(policyNumber, nameof(policyNumber), 100);
        GroupNumber = Optional(groupNumber, nameof(groupNumber), 100);
        Coverage = coverage ?? throw new ArgumentNullException(nameof(coverage));
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        Status = InsuranceVerificationStatus.NotRequested;

        Id = Guid.NewGuid();
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public void UpdateDetails(
        string providerName,
        string policyNumber,
        InsuranceCoverage coverage,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo = null,
        string? groupNumber = null)
    {
        ValidateEffectivePeriod(effectiveFrom, effectiveTo);

        ProviderName = Require(providerName, nameof(providerName), 150);
        PolicyNumber = Require(policyNumber, nameof(policyNumber), 100);
        GroupNumber = Optional(groupNumber, nameof(groupNumber), 100);
        Coverage = coverage ?? throw new ArgumentNullException(nameof(coverage));
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;

        // Changed policy details must be verified again.
        Status = InsuranceVerificationStatus.NotRequested;
        Touch();
    }

    public void RequestVerification()
    {
        InsuranceVerificationRule.EnsureCanRequestVerification(this, DateOnly.FromDateTime(DateTime.UtcNow));

        _verifications.Add(new InsuranceVerification(DateTimeOffset.UtcNow));
        Status = InsuranceVerificationStatus.Pending;
        Touch();
    }

    public void RecordVerificationResult(bool isVerified, string? notes = null)
    {
        if (Status != InsuranceVerificationStatus.Pending)
        {
            throw new InsuranceDomainException("No verification is pending.");
        }

        var pending = _verifications.LastOrDefault(v => v.Status == InsuranceVerificationStatus.Pending);
        if (pending is null)
        {
            throw new InsuranceDomainException("No verification is pending.");
        }

        pending.Complete(isVerified, notes);
        Status = isVerified
            ? InsuranceVerificationStatus.Verified
            : InsuranceVerificationStatus.Rejected;
        Touch();
    }

    public void MarkExpired()
    {
        if (!EffectiveTo.HasValue || EffectiveTo.Value >= DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new InsuranceDomainException("The insurance policy has not expired.");
        }

        Status = InsuranceVerificationStatus.Expired;
        Touch();
    }

    private static void ValidateEffectivePeriod(DateOnly effectiveFrom, DateOnly? effectiveTo)
    {
        if (effectiveFrom == default)
        {
            throw new InsuranceDomainException("Effective-from date is required.");
        }

        if (effectiveTo.HasValue && effectiveTo.Value <= effectiveFrom)
        {
            throw new InsuranceDomainException("Effective-to date must be after effective-from date.");
        }
    }

    private static string Require(string value, string paramName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InsuranceDomainException($"{paramName} is required.");
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new InsuranceDomainException($"{paramName} cannot exceed {maxLength} characters.");
        }

        return trimmed;
    }

    private static string? Optional(string? value, string paramName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new InsuranceDomainException($"{paramName} cannot exceed {maxLength} characters.");
        }

        return trimmed;
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
