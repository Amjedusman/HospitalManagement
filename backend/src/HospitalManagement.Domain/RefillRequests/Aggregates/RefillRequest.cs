using HospitalManagement.Domain.RefillRequests.Enums;
using HospitalManagement.Domain.RefillRequests.Exceptions;
using HospitalManagement.Domain.RefillRequests.Rules;

namespace HospitalManagement.Domain.RefillRequests.Aggregates;

public sealed class RefillRequest
{
    public Guid Id { get; private set; }
    public Guid MedicationId { get; private set; }
    public Guid PatientId { get; private set; }
    public DateTimeOffset RequestedAt { get; private set; }
    public RefillRequestStatus Status { get; private set; }
    public Guid? ReviewedBy { get; private set; }
    public DateTimeOffset? ReviewedAt { get; private set; }
    public string? Notes { get; private set; }
    public DateTimeOffset? DispensedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private RefillRequest()
    {
    }

    public RefillRequest(Guid medicationId, Guid patientId)
    {
        if (medicationId == Guid.Empty)
        {
            throw new RefillRequestDomainException("Medication id is required.");
        }

        if (patientId == Guid.Empty)
        {
            throw new RefillRequestDomainException("Patient id is required.");
        }

        Id = Guid.NewGuid();
        MedicationId = medicationId;
        PatientId = patientId;
        RequestedAt = DateTimeOffset.UtcNow;
        Status = RefillRequestStatus.Submitted;
        UpdatedAt = RequestedAt;
    }

    public void StartReview(Guid reviewerId)
    {
        if (!RefillRequestTransitionRule.CanStartReview(Status))
        {
            throw new RefillRequestDomainException("The refill request cannot enter review in its current state.");
        }

        ValidateReviewer(reviewerId);
        Status = RefillRequestStatus.UnderReview;
        ReviewedBy = reviewerId;
        ReviewedAt = DateTimeOffset.UtcNow;
        Touch();
    }

    public void Approve(Guid reviewerId, string? notes = null)
    {
        if (!RefillRequestTransitionRule.CanApprove(Status))
        {
            throw new RefillRequestDomainException("Only a refill request under review can be approved.");
        }

        ValidateReviewer(reviewerId);
        var validatedNotes = ValidateNotes(notes);

        Status = RefillRequestStatus.Approved;
        ReviewedBy = reviewerId;
        ReviewedAt = DateTimeOffset.UtcNow;
        Notes = validatedNotes;
        Touch();
    }

    public void Reject(Guid reviewerId, string reason)
    {
        if (!RefillRequestTransitionRule.CanReject(Status))
        {
            throw new RefillRequestDomainException("Only a refill request under review can be rejected.");
        }

        ValidateReviewer(reviewerId);

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new RefillRequestDomainException("A rejection reason is required.");
        }

        var validatedNotes = ValidateNotes(reason);

        Status = RefillRequestStatus.Rejected;
        ReviewedBy = reviewerId;
        ReviewedAt = DateTimeOffset.UtcNow;
        Notes = validatedNotes;
        Touch();
    }

    public void MarkDispensed()
    {
        if (!RefillRequestTransitionRule.CanDispense(Status))
        {
            throw new RefillRequestDomainException("Only an approved refill request can be dispensed.");
        }

        Status = RefillRequestStatus.Dispensed;
        DispensedAt = DateTimeOffset.UtcNow;
        Touch();
    }

    public void Cancel()
    {
        if (!RefillRequestTransitionRule.CanCancel(Status))
        {
            throw new RefillRequestDomainException("The refill request cannot be cancelled in its current state.");
        }

        Status = RefillRequestStatus.Cancelled;
        Touch();
    }

    private static void ValidateReviewer(Guid reviewerId)
    {
        if (reviewerId == Guid.Empty)
        {
            throw new RefillRequestDomainException("Reviewer id is required.");
        }
    }

    private static string? ValidateNotes(string? notes)
    {
        if (string.IsNullOrWhiteSpace(notes))
        {
            return null;
        }

        var trimmed = notes.Trim();
        if (trimmed.Length > 1000)
        {
            throw new RefillRequestDomainException("Refill request notes cannot exceed 1000 characters.");
        }

        return trimmed;
    }

    private void Touch() => UpdatedAt = DateTimeOffset.UtcNow;
}
