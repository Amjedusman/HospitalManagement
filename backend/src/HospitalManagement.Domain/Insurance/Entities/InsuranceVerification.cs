using HospitalManagement.Domain.Insurance.Enums;
using HospitalManagement.Domain.Insurance.Exceptions;

namespace HospitalManagement.Domain.Insurance.Entities;

public sealed class InsuranceVerification
{
    public Guid Id { get; private set; }
    public DateTimeOffset RequestedAt { get; private set; }
    public InsuranceVerificationStatus Status { get; private set; }
    public DateTimeOffset? VerifiedAt { get; private set; }
    public string? Notes { get; private set; }

    private InsuranceVerification()
    {
    }

    internal InsuranceVerification(DateTimeOffset requestedAt)
    {
        if (requestedAt == default)
        {
            throw new InsuranceDomainException("Verification request time is required.");
        }

        Id = Guid.NewGuid();
        RequestedAt = requestedAt;
        Status = InsuranceVerificationStatus.Pending;
    }

    public void Complete(bool isVerified, string? notes = null)
    {
        if (Status != InsuranceVerificationStatus.Pending)
        {
            throw new InsuranceDomainException("Only a pending verification can be completed.");
        }

        var trimmedNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        if (trimmedNotes is { Length: > 2000 })
        {
            throw new InsuranceDomainException("Verification notes cannot exceed 2000 characters.");
        }

        Status = isVerified ? InsuranceVerificationStatus.Verified : InsuranceVerificationStatus.Rejected;
        VerifiedAt = DateTimeOffset.UtcNow;
        Notes = trimmedNotes;
    }
}
